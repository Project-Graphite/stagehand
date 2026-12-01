using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Stagehand
{
    sealed class CoolerLightingMatch
    {
        readonly Settings settings;
        readonly System.Windows.Threading.DispatcherTimer wait = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        string matched;
        bool matching;

        public CoolerLightingMatch(Settings settings)
        {
            this.settings = settings;
            settings.Changed += Schedule;
            wait.Tick += async (s, e) =>
            {
                wait.Stop();
                await MatchAsync();
            };
            Schedule();
        }

        public void Schedule()
        {
            if (settings.CoolerLightingColours == "Off") return;
            wait.Stop();
            wait.Start();
        }

        async Task MatchAsync()
        {
            if (matching)
            {
                Schedule();
                return;
            }
            var colour = LightingProfiles.PrimaryColour(LightingProfiles.Load().Active);
            var key = colour + settings.CoolerLightingColours;
            if (colour == null || settings.CoolerLightingColours == "Off" || key == matched) return;
            matching = true;
            try
            {
                if (await LConnect.Available() && await CaseScreens.MatchLightingAsync(colour.Value, settings.CoolerLightingColours == "All")) matched = key;
            }
            catch (Exception error) when (error is System.Net.Http.HttpRequestException || error is TaskCanceledException || error is InvalidOperationException || error is IOException)
            {
                Log.Write("cooler colours: " + error.Message);
            }
            finally
            {
                matching = false;
            }
        }
    }

    static class CaseScreens
    {
        const int ApplySeconds = 60, BackgroundSeconds = 900;
        const string OnBackground = "-on-", BlackSaver = "stagehand-black-", DefaultSaver = "ScreenSaverDefault";
        const string Fit = "scale=2288:1080:force_original_aspect_ratio=increase,crop=2288:1080,setsar=1,fps=30";
        const string Encode = "-pix_fmt yuv420p -c:v libx264 -x264opts bframes=0 -profile:v baseline -preset superfast -crf 25 -r 30";
        static readonly string[] Pictures = { ".png", ".jpg", ".jpeg", ".bmp", ".webp" };
        static readonly string Uploaded = Path.Combine(LConnect.DataFolder, "uploaded", "hydroshift-ii-oled-curve");
        static readonly string Backgrounds = Path.Combine(Uploaded, "fullscreen"), Composed = Path.Combine(Uploaded, "dynamic-themeinfo"), Savers = Path.Combine(Uploaded, "screen-saver");
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly Dictionary<string, string> CoolerSettings = new Dictionary<string, string>
        {
            ["on"] = "SetIsScreenOn", ["brightness"] = "SetScreenBrightness", ["offlineClock"] = "SetOfflineModeClock", ["tubeOrientation"] = "SetTubeOrientation"
        };
        static readonly Dictionary<string, List<object>> templates = new Dictionary<string, List<object>>();
        static readonly Dictionary<string, byte[]> stills = new Dictionary<string, byte[]>();
        static int stillVersion;

        public static byte[] Still(string key) => key != null && stills.TryGetValue(key, out var still) ? still : null;

        public static string Resolve(string path)
        {
            if (string.IsNullOrEmpty(path) || path.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;
            try
            {
                var full = Path.GetFullPath(path);
                return full.StartsWith(LConnect.DataFolder, StringComparison.OrdinalIgnoreCase) && File.Exists(full) ? full : null;
            }
            catch (Exception error) when (error is ArgumentException || error is NotSupportedException || error is IOException)
            {
                return null;
            }
        }

        static string FileUrl(string path)
        {
            var file = Resolve(path);
            return file == null ? null : SettingsWindow.MediaOrigin + "lconnect?path=" + Uri.EscapeDataString(file) + "&v=" + File.GetLastWriteTimeUtc(file).Ticks;
        }

        static async Task<string> FanPath() => (await LConnect.Controllers(LConnect.FanScreenType)).First();

        static async Task<string> CoolerPath() => (await LConnect.Controllers(LConnect.CoolerType)).First();

        static async Task<object> Optional(string path, string type, string body)
        {
            try
            {
                return await LConnect.Device(path, type, body);
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        static object Preview(object data, string key)
        {
            if (!(data is Dictionary<string, object> preview)) return null;
            if (preview["JpgBinary"] is string jpeg)
            {
                stills[key] = Convert.FromBase64String(jpeg);
                return new { url = SettingsWindow.MediaOrigin + "screen-still?key=" + Uri.EscapeDataString(key) + "&v=" + ++stillVersion, video = false };
            }
            var url = FileUrl(preview["FilePath"] as string);
            return url == null ? null : new { url, video = (bool)preview["IsVideo"] };
        }

        public static async Task<Dictionary<string, object>> StateAsync()
        {
            var switches = CaseSwitches.Load();
            var fans = new List<object>();
            var fanPath = (await LConnect.Controllers(LConnect.FanScreenType)).FirstOrDefault();
            if (fanPath != null)
                foreach (var group in (await LConnect.FanScreenGroups(fanPath)).Where(group => (bool)group["IsOnline"]))
                {
                    var hubId = (string)group["HubID"];
                    var screens = new List<object>();
                    foreach (var pos in ((IEnumerable)group["MemberPosIndexes"]).Cast<object>().Select(Convert.ToInt32))
                        screens.Add(new { pos, preview = Preview(await Optional(fanPath, "GetPreviewBackground", Json.Serialize(new { HubID = hubId, PosIndex = pos })), "fan-" + hubId + "-" + pos) });
                    fans.Add(new
                    {
                        hubId,
                        name = (string)group["Name"],
                        brightness = Convert.ToInt32(group["Brightness"]),
                        restoreLevel = switches.FanScreenRestoreLevel(hubId),
                        rotation = Convert.ToInt32(group["Rotation"]),
                        screens
                    });
                }
            var coolerPath = (await LConnect.Controllers(LConnect.CoolerType)).FirstOrDefault();
            return new Dictionary<string, object> { ["fans"] = fans, ["cooler"] = coolerPath == null ? null : await CoolerStateAsync(coolerPath) };
        }

        sealed class CoolerShown
        {
            public Dictionary<string, object> Preview;
            public string Own, Overlay, Look;
            public bool OnOwn;
        }

        static async Task<CoolerShown> ShownAsync(string path)
        {
            var overlay = await Optional(path, "GetOverlaySnapshot", "0") as string;
            var content = Convert.ToInt32(await LConnect.Device(path, "GetAppliedFullScreenContentType", ""));
            var shown = content == 0 ? null : await Optional(path, "GetPreviewBackground", "0") as Dictionary<string, object>;
            var shownName = Path.GetFileNameWithoutExtension(shown?["FilePath"] as string ?? "");
            var own = await OwnBackgroundAsync(path);
            var onOwn = content == 2 && own != null && (shownName == Name(own) || shownName.EndsWith(OnBackground + Name(own), StringComparison.Ordinal));
            return new CoolerShown
            {
                Preview = shown, Own = own, Overlay = overlay, OnOwn = onOwn,
                Look = content == 0 ? "3d" : content == 1 ? "2d" : onOwn && !Drawn(overlay) ? "background" : "theme"
            };
        }

        static async Task<string> UnsplitCoolerAsync()
        {
            var path = (await LConnect.Controllers(LConnect.CoolerType)).FirstOrDefault();
            return path != null && Convert.ToInt32(await LConnect.Device(path, "GetScreenSplitType", "")) == 0 ? path : null;
        }

        public static async Task<ThemeCooler> SnapshotCoolerAsync()
        {
            var path = await UnsplitCoolerAsync();
            if (path == null) return null;
            var shown = await ShownAsync(path);
            return new ThemeCooler
            {
                Look = shown.Look,
                Template = shown.Look == "2d" ? (string)await LConnect.Device(path, "GetFullScreen2DSelectedTemplateId", "")
                    : shown.Look == "3d" ? (string)await LConnect.Device(path, "GetFullScreen3DSelectedTemplateId", "")
                    : shown.Look == "theme" ? (string)await LConnect.Device(path, "GetThemeInfoId", "0") : "",
                OnBackground = shown.Look == "theme" && shown.OnOwn,
                Background = shown.OnOwn ? shown.Own : ""
            };
        }

        public static async Task ApplyCoolerLookAsync(ThemeCooler look)
        {
            if ((look.Look == "background" || look.OnBackground) && !File.Exists(look.Background)) throw new InvalidOperationException("The cooler background saved in this theme no longer exists.");
            if (look.Background.Length > 0) await LConnect.Device(await CoolerPath(), "SetCustomThemeImageVideoFilePath", Json.Serialize(new { ScreenType = 0, FilePath = look.Background }));
            await ApplyCoolerAsync(look.Look, look.Template, look.OnBackground);
        }

        public static async Task<bool> MatchLightingAsync(System.Windows.Media.Color colour, bool text)
        {
            var path = await UnsplitCoolerAsync();
            if (path == null) return false;
            var shown = await ShownAsync(path);
            if (shown.Look != "theme") return false;
            var id = (string)await LConnect.Device(path, "GetThemeInfoId", "0");
            bool Same(Dictionary<string, object> old) => Convert.ToInt32(old["R"]) == colour.R && Convert.ToInt32(old["G"]) == colour.G && Convert.ToInt32(old["B"]) == colour.B;
            var changed = false;
            foreach (Dictionary<string, object> component in (IEnumerable)await LConnect.Device(path, "GetThemeInfoComponents", Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 })))
            {
                var setting = (Dictionary<string, object>)await LConnect.Device(path, "GetThemeInfoComponentSetting", Json.Serialize(new { ScreenType = 0, Key = component["Key"] }));
                var touched = false;
                foreach (var key in text ? new[] { "MainColors", "Colors1", "Colors2" } : new[] { "MainColors" })
                {
                    if (!(setting[key] is ArrayList colours) || colours.Cast<Dictionary<string, object>>().All(Same)) continue;
                    setting[key] = colours.Cast<Dictionary<string, object>>().Select(old => new { A = old["A"], colour.R, colour.G, colour.B }).ToList();
                    touched = true;
                }
                if (!touched) continue;
                await LConnect.Device(path, "UpdateThemeInfoComponentSetting", Json.Serialize(new { ScreenType = 0, Setting = setting }));
                changed = true;
            }
            if (changed) await SaveThemeAsync(id, shown.OnOwn);
            return true;
        }

        static async Task<object> CoolerStateAsync(string path)
        {
            var current = await ShownAsync(path);
            var own = current.Own;
            var saver = (Dictionary<string, object>)await LConnect.Device(path, "GetScreenSaverSettings", "");
            var saverName = Path.GetFileNameWithoutExtension((string)saver["VideoPath"] ?? "");
            var black = saverName.StartsWith(BlackSaver, StringComparison.Ordinal);
            return new
            {
                on = (bool)await LConnect.Device(path, "GetIsScreenOn", ""),
                brightness = Convert.ToInt32(await LConnect.Device(path, "GetScreenBrightness", "")),
                offlineClock = (bool)await LConnect.Device(path, "GetOfflineModeClock", ""),
                tubeOrientation = Convert.ToInt32(await LConnect.Device(path, "GetTubeOrientation", "")),
                split = Convert.ToInt32(await LConnect.Device(path, "GetScreenSplitType", "")),
                look = current.Look,
                themeOnBackground = current.OnOwn,
                template2d = (string)await LConnect.Device(path, "GetFullScreen2DSelectedTemplateId", ""),
                template3d = (string)await LConnect.Device(path, "GetFullScreen3DSelectedTemplateId", ""),
                themeInfoId = (string)await LConnect.Device(path, "GetThemeInfoId", "0"),
                preview = Preview(current.Preview, "cooler"),
                overlay = FileUrl(current.Overlay),
                background = own == null ? null : new { name = Title(own), preview = new { url = FileUrl(own), video = !Pictures.Contains(Path.GetExtension(own).ToLowerInvariant()) } },
                screensaver = new
                {
                    mode = saverName == "" ? "off" : black ? "black" : saverName == DefaultSaver ? "animation" : "video",
                    interval = Convert.ToInt32(saver["Interval"]),
                    seconds = black ? int.Parse(saverName.Substring(BlackSaver.Length)) : 60
                }
            };
        }

        static async Task<string> OwnBackgroundAsync(string path) =>
            await LConnect.Device(path, "GetCustomThemeImageVideoFilePath", "0") is string file && File.Exists(file) ? file : null;

        static string Name(string file) => Path.GetFileNameWithoutExtension(file);

        static string Title(string file)
        {
            var parts = Name(file).Split(new[] { '-' }, 3);
            return parts.Length == 3 && parts[0] == "stagehand" ? parts[2] : Name(file);
        }

        static bool Drawn(string overlay)
        {
            if (overlay == null) return false;
            try
            {
                using (var image = new Bitmap(new MemoryStream(File.ReadAllBytes(overlay))))
                {
                    var data = image.LockBits(new Rectangle(0, 0, image.Width, image.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    var pixels = new byte[data.Stride * data.Height];
                    Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                    image.UnlockBits(data);
                    for (var alpha = 3; alpha < pixels.Length; alpha += 4)
                        if (pixels[alpha] != 0) return true;
                    return false;
                }
            }
            catch (Exception error) when (error is IOException || error is ArgumentException)
            {
                return true;
            }
        }

        public static async Task<List<object>> TemplatesAsync(string kind)
        {
            if (templates.TryGetValue(kind, out var cached)) return cached;
            List<object> list;
            if (kind == "fan")
                list = await Items(await FanPath(), "GetTemplates", item => true, item => new { id = (string)item["Id"], preview = FileUrl((string)item["PreviewImagePath"]), scope = Convert.ToInt32(item["Scope"]), type = Convert.ToInt32(item["DataSourceType"]), landscape = (bool)item["IsLandscape"] });
            else if (kind == "startup")
                list = await Items(await FanPath(), "GetWirelessTemplates", item => true, item => new { id = (string)item["Id"], preview = FileUrl((string)item["PreviewImagePath"]), scope = 0, type = 0 });
            else if (kind == "theme")
                list = await Items(await CoolerPath(), "GetThemeInfos", item => true, item => new { id = (string)item["Id"], preview = FileUrl((string)item["PreviewImagePath"]), scope = 0, type = Convert.ToInt32(item["StyleType"]) });
            else if (kind == "cooler2d" || kind == "cooler3d")
                list = await Items(await CoolerPath(), "GetTemplates", item => Convert.ToInt32(item["Type"]) == (kind == "cooler2d" ? 0 : 1), item => new { id = (string)item["Id"], preview = FileUrl((string)item["PreviewImagePath"]), scope = 0, type = 0 });
            else throw new InvalidOperationException("Unknown template list " + kind);
            return templates[kind] = list;
        }

        static async Task<List<object>> Items(string path, string type, Func<Dictionary<string, object>, bool> keep, Func<Dictionary<string, object>, object> describe) =>
            ((IEnumerable)await LConnect.Device(path, type, "")).Cast<Dictionary<string, object>>().Where(keep).Select(describe).ToList();

        public static async Task SetFanBrightnessAsync(string hubId, int level)
        {
            var path = await FanPath();
            if (level == 0)
            {
                var current = Convert.ToInt32(await LConnect.Device(path, "GetBrightness", Json.Serialize(new { HubID = hubId })));
                if (current > 0)
                {
                    var switches = CaseSwitches.Load();
                    switches.FanScreenLastLevel[hubId] = current;
                    switches.Save();
                }
            }
            await LConnect.SetFanScreenBrightness(path, hubId, Math.Max(0, Math.Min(100, level)));
        }

        public static async Task SetFanRotationAsync(string hubId, int rotation)
        {
            await LConnect.Device(await FanPath(), "SetRotation", Json.Serialize(new { HubID = hubId, Rotation = Math.Max(0, Math.Min(3, rotation)) }), ApplySeconds);
        }

        public static async Task ApplyFanTemplateAsync(string hubId, int pos, string id, int scope, bool all)
        {
            var path = await FanPath();
            if (scope == 0) await LConnect.Device(path, "ApplyTemplate", Json.Serialize(new { HubID = hubId, PosIndex = pos, ThemeId = id, SyncToAll = all }), ApplySeconds);
            else await LConnect.Device(path, "ApplyTemplateVGroup", Json.Serialize(new { HubID = hubId, Combo = scope == 1 ? 1 : 3, ThemeId = id }), ApplySeconds);
        }

        public static async Task ApplyFanStartupAsync(string hubId, int pos, string id, bool all)
        {
            await LConnect.Device(await FanPath(), "ApplyStartupScreen", Json.Serialize(new { HubID = hubId, PosIndex = pos, SyncToAll = all, IsUploadedImage = false, ThemeTag = id, ImagePath = "", FanMacStr = "" }), ApplySeconds);
        }

        public static async Task SetFanBackgroundAsync(string hubId, int pos, string file)
        {
            var path = await FanPath();
            var target = new { HubID = hubId, Target = new { Kind = 0, ScreenPosIndex = pos, VGroupCombo = 1 } };
            await LConnect.Device(path, "SetCustomThemeImageVideoFilePath", Json.Serialize(new { target.HubID, target.Target, Path = file }));
            await LConnect.Device(path, "ApplyBackgroundOnlyCustomTheme", Json.Serialize(target), BackgroundSeconds);
        }

        public static async Task SetCoolerAsync(Dictionary<string, object> changes)
        {
            var path = await CoolerPath();
            foreach (var change in changes)
            {
                if (!CoolerSettings.TryGetValue(change.Key, out var type)) throw new InvalidOperationException("Unknown cooler setting " + change.Key);
                await LConnect.Device(path, type, Json.Serialize(change.Value));
            }
            await KeepAsync(path);
        }

        public static async Task ApplyCoolerAsync(string kind, string id, bool onBackground)
        {
            var path = await CoolerPath();
            if (kind == "2d") await LConnect.Device(path, "Apply2DTemplate", Json.Serialize(id), ApplySeconds);
            else if (kind == "3d") await LConnect.Device(path, "Apply3DTemplate", Json.Serialize(id), ApplySeconds);
            else if (kind == "theme") await ApplyThemeAsync(path, id, onBackground ? await OwnBackgroundAsync(path) : null);
            else if (kind == "background") await ShowBackgroundAsync(path, await OwnBackgroundAsync(path));
            else throw new InvalidOperationException("Unknown cooler look " + kind);
            await KeepAsync(path);
        }

        static Task KeepAsync(string path) => LConnect.Device(path, "SaveProfile", "");

        static async Task ShowBackgroundAsync(string path, string file)
        {
            await LConnect.Device(path, "SetCustomThemeImageVideoFilePath", Json.Serialize(new { ScreenType = 0, FilePath = file }));
            await LConnect.Device(path, "ApplyBackgroundOnlyCustomTheme", "0", ApplySeconds);
        }

        static async Task ApplyThemeAsync(string path, string id, string background)
        {
            var animation = await LConnect.Device(path, "GetThemeInfoVideoPath", Json.Serialize(id)) as string;
            var name = "stagehand-theme-" + DateTime.Now.Ticks + OnBackground + (background == null ? "black" : Name(background));
            var shown = animation == null ? background ?? "" : await RenderAsync(Composed, name, background, animation);
            await LConnect.Device(path, "SetCustomThemeDynamicModularsVideoPath", Json.Serialize(new { ScreenType = 0, FilePath = shown }));
            await LConnect.Device(path, "SetThemeInfoId", Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 }));
            await LConnect.Device(path, "ApplyThemeInfo", "0", ApplySeconds);
            if (animation != null) Prune(Composed, name);
        }

        public static async Task SetCoolerBackgroundAsync(string file, string wallpaper, bool still, bool underTheme)
        {
            var path = await CoolerPath();
            var source = wallpaper == null ? file : still ? WallpaperEngine.Find(wallpaper).PreviewPath : WallpaperVideo(wallpaper);
            var title = wallpaper == null ? Path.GetFileNameWithoutExtension(file) : WallpaperEngine.Find(wallpaper).Title;
            var name = "stagehand-" + DateTime.Now.Ticks + "-" + new string(title.Select(c => c == '.' || Path.GetInvalidFileNameChars().Contains(c) ? ' ' : c).Take(60).ToArray()).Trim();
            var background = await RenderAsync(Backgrounds, name, source, null);
            if (underTheme)
            {
                await LConnect.Device(path, "SetCustomThemeImageVideoFilePath", Json.Serialize(new { ScreenType = 0, FilePath = background }));
                await ApplyThemeAsync(path, (string)await LConnect.Device(path, "GetThemeInfoId", "0"), background);
            }
            else await ShowBackgroundAsync(path, background);
            await KeepAsync(path);
            Prune(Backgrounds, name);
        }

        static string WallpaperVideo(string project) =>
            Path.Combine(Path.GetDirectoryName(project), (string)Json.Deserialize<Dictionary<string, object>>(File.ReadAllText(project, Encoding.UTF8))["file"]);

        public static async Task SetCoolerScreensaverAsync(string mode, int interval, int seconds)
        {
            var path = await CoolerPath();
            var current = (Dictionary<string, object>)await LConnect.Device(path, "GetScreenSaverSettings", "");
            var video = (string)current["VideoPath"];
            var brightness = Convert.ToInt32(current["Brightness"]);
            if (mode == "black")
            {
                var black = Path.Combine(Savers, BlackSaver + seconds);
                if (!File.Exists(black + ".mp4") || !File.Exists(black + ".h264"))
                    await EncodeAsync("-f lavfi -i color=black:s=2288x1080:r=30:d=" + seconds, "[0:v]null", black);
                video = black + ".mp4";
                brightness = 0;
            }
            else if (mode == "animation")
            {
                video = Path.Combine(Savers, DefaultSaver + ".h264");
                brightness = Convert.ToInt32(await LConnect.Device(path, "GetScreenBrightness", ""));
            }
            else if (mode == "off") video = "";
            else if (mode != "video") throw new InvalidOperationException("Unknown screen saver " + mode);
            await LConnect.Device(path, "SetScreenSaverSettings", Json.Serialize(new { Brightness = brightness, Interval = interval, VideoPath = video }));
        }

        static async Task<string> RenderAsync(string folder, string name, string background, string animation)
        {
            Directory.CreateDirectory(folder);
            var output = Path.Combine(folder, name);
            var still = background != null && Pictures.Contains(Path.GetExtension(background).ToLowerInvariant());
            if (still && animation == null)
            {
                await ConvertAsync("-i \"" + background + "\" -vf \"" + Fit + "\" -frames:v 1 -q:v 2 \"" + output + ".jpg\"");
                return output + ".jpg";
            }
            var inputs = background == null ? "-f lavfi -i color=black:s=2288x1080:r=30" : (still ? "-loop 1 " : "") + "-i \"" + background + "\"";
            var frames = "[0:v]" + Fit;
            if (animation != null)
            {
                inputs += (background == null || still ? "" : " -stream_loop -1") + " -i \"" + animation + "\"";
                frames += "[back];[1:v]transpose=2[front];[back][front]overlay=shortest=1";
            }
            await EncodeAsync(inputs, frames, output);
            return output + ".mp4";
        }

        static Task EncodeAsync(string inputs, string frames, string output) =>
            ConvertAsync(inputs + " -filter_complex \"" + frames + ",split[shown][sent];[sent]transpose=1,eq=brightness=-0.1:contrast=0.9[device]\" -map [shown] " + Encode + " -f mp4 \"" + output + ".mp4\" -map [device] " + Encode + " -f h264 \"" + output + ".h264\"");

        static Task ConvertAsync(string arguments) => Task.Run(() =>
        {
            var service = ((string)Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\LConnectService", "ImagePath", "")).Trim('"');
            var converter = new ProcessStartInfo(Path.Combine(Path.GetDirectoryName(service), "x64", "ffmpeg.exe"), "-hide_banner -loglevel error -y " + arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true
            };
            using (var ffmpeg = Process.Start(converter))
            {
                var errors = ffmpeg.StandardError.ReadToEnd().Trim();
                ffmpeg.WaitForExit();
                if (ffmpeg.ExitCode != 0) throw new InvalidOperationException("Converting for the cooler failed: " + errors.Split('\n').Last());
            }
        });

        static void Prune(string folder, string keep)
        {
            var themed = new HashSet<string>(LightingProfiles.Load().Themes.Where(theme => theme.Cooler != null).Select(theme => Name(theme.Cooler.Background)));
            foreach (var file in Directory.GetFiles(folder, "stagehand-*").Where(file => Name(file) != keep && !themed.Contains(Name(file))))
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    Log.Write("cooler: couldn't remove " + file + ": " + error.Message);
                }
            }
        }

        public static async Task<object> ThemeWidgetsAsync(string id)
        {
            var path = await CoolerPath();
            var theme = Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 });
            var widgets = new List<object>();
            foreach (Dictionary<string, object> component in (IEnumerable)await LConnect.Device(path, "GetThemeInfoComponents", theme))
                widgets.Add(new
                {
                    key = (string)component["Key"],
                    type = Convert.ToInt32(component["Type"]),
                    sources = (component["SupportedDataSources"] as IEnumerable ?? new object[0]).Cast<Dictionary<string, object>>()
                        .Select(source => new { id = (string)source["Id"], label = (bool)source["IsFixedName"] ? (string)source["FixedName"] : source["Placeholder1"] + " (" + source["Placeholder2"] + ")" }),
                    setting = await LConnect.Device(path, "GetThemeInfoComponentSetting", Json.Serialize(new { ScreenType = 0, Key = component["Key"] }))
                });
            return new { widgets, preview = await WidgetsPreviewAsync(path, theme) };
        }

        public static async Task<string> SetThemeWidgetAsync(string id, object setting)
        {
            var path = await CoolerPath();
            await LConnect.Device(path, "UpdateThemeInfoComponentSetting", Json.Serialize(new { ScreenType = 0, Setting = setting }));
            return await WidgetsPreviewAsync(path, Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 }));
        }

        static async Task<string> WidgetsPreviewAsync(string path, string theme)
        {
            if (!(await Optional(path, "GetThemeInfoBufferPreview", theme) is string png)) return null;
            stills["cooler-widgets"] = Convert.FromBase64String(png);
            return SettingsWindow.MediaOrigin + "screen-still?key=cooler-widgets&v=" + ++stillVersion;
        }

        public static async Task SaveThemeAsync(string id, bool onBackground)
        {
            var path = await CoolerPath();
            await LConnect.Device(path, "CommitThemeInfoBuffer", Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 }), ApplySeconds);
            templates.Remove("theme");
            await ApplyThemeAsync(path, id, onBackground ? await OwnBackgroundAsync(path) : null);
            await KeepAsync(path);
        }

        public static async Task<object> ResetThemeAsync(string id)
        {
            var path = await CoolerPath();
            await LConnect.Device(path, "RevertThemeInfoSetting", Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 }), ApplySeconds);
            await KeepAsync(path);
            templates.Remove("theme");
            return await ThemeWidgetsAsync(id);
        }
    }
}
