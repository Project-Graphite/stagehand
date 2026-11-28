using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Stagehand
{
    static class CaseScreens
    {
        const int ApplySeconds = 60, BackgroundSeconds = 900;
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

        static async Task<object> CoolerStateAsync(string path)
        {
            var overlay = await Optional(path, "GetOverlaySnapshot", "0") as string;
            var content = Convert.ToInt32(await LConnect.Device(path, "GetAppliedFullScreenContentType", ""));
            return new
            {
                on = (bool)await LConnect.Device(path, "GetIsScreenOn", ""),
                brightness = Convert.ToInt32(await LConnect.Device(path, "GetScreenBrightness", "")),
                offlineClock = (bool)await LConnect.Device(path, "GetOfflineModeClock", ""),
                tubeOrientation = Convert.ToInt32(await LConnect.Device(path, "GetTubeOrientation", "")),
                split = Convert.ToInt32(await LConnect.Device(path, "GetScreenSplitType", "")),
                content,
                template2d = (string)await LConnect.Device(path, "GetFullScreen2DSelectedTemplateId", ""),
                template3d = (string)await LConnect.Device(path, "GetFullScreen3DSelectedTemplateId", ""),
                themeInfoId = (string)await LConnect.Device(path, "GetThemeInfoId", "0"),
                preview = content == 0 ? null : Preview(await Optional(path, "GetPreviewBackground", "0"), "cooler"),
                overlay = FileUrl(overlay)
            };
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
        }

        public static async Task ApplyCoolerAsync(string kind, string id)
        {
            var path = await CoolerPath();
            if (kind == "2d") await LConnect.Device(path, "Apply2DTemplate", Json.Serialize(id), ApplySeconds);
            else if (kind == "3d") await LConnect.Device(path, "Apply3DTemplate", Json.Serialize(id), ApplySeconds);
            else if (kind == "theme")
            {
                await LConnect.Device(path, "SetThemeInfoId", Json.Serialize(new { ThemeInfoID = id, ScreenType = 0 }));
                await LConnect.Device(path, "ApplyThemeInfo", "0", ApplySeconds);
            }
            else throw new InvalidOperationException("Unknown cooler look " + kind);
        }

        public static async Task SetCoolerBackgroundAsync(string file)
        {
            var path = await CoolerPath();
            await LConnect.Device(path, "SetCustomThemeImageVideoFilePath", Json.Serialize(new { ScreenType = 0, FilePath = file }));
            await LConnect.Device(path, "ApplyBackgroundOnlyCustomTheme", "0", BackgroundSeconds);
        }
    }
}
