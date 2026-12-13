using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace Stagehand
{
    sealed class ThemeCooler
    {
        public string Look = "theme";
        public string Template = "";
    }

    sealed class ThemeFan
    {
        public string Hub = "";
        public int Pos = 0;
        public string Template = "";
        public int Scope = 0;
        public bool All = false;
    }

    static class DeviceLook
    {
        public static void Check(string device, string mode, string[] modes, string colour, int brightness)
        {
            if (!modes.Contains(mode)) throw new InvalidOperationException("Unknown " + device + " lighting mode " + mode);
            if (!System.Text.RegularExpressions.Regex.IsMatch(colour ?? "", "^#[0-9A-Fa-f]{6}$")) throw new InvalidOperationException("Pick a " + device + " colour.");
            if (brightness < 0 || brightness > 100) throw new InvalidOperationException("The " + device + " brightness is 0 to 100%.");
        }
    }

    sealed class ThemeKeyboard
    {
        public string Mode = "Own";
        public int Effect = 1;
        public int Speed = 50;
        public string Colour = "#FFFFFF";
        public int Brightness = 100;
        public bool FollowGlitch = true;
        public bool FollowMusic = true;

        public static ThemeKeyboard From(KeyboardLight light) => new ThemeKeyboard
        {
            Mode = light.Mode == "Case" ? "Case" : "Own", Effect = light.Effect, Speed = light.Speed, Colour = light.Colour,
            Brightness = light.Brightness, FollowGlitch = light.FollowGlitch, FollowMusic = light.FollowMusic
        };

        public static ThemeKeyboard Parse(string value)
        {
            var look = new JavaScriptSerializer().Deserialize<ThemeKeyboard>(value);
            look.Validate();
            return look;
        }

        public void Validate()
        {
            DeviceLook.Check("keyboard", Mode, new[] { "Own", "Case" }, Colour, Brightness);
            if (Effect < 0 || Effect > 255) throw new InvalidOperationException("Unknown keyboard effect " + Effect);
            if (Speed < 0 || Speed > 100) throw new InvalidOperationException("The keyboard effect speed is 0 to 100%.");
        }

        public void ApplyTo(KeyboardLight light)
        {
            light.Mode = Mode;
            light.Effect = Effect;
            light.Speed = Speed;
            light.Colour = Colour;
            light.Brightness = Brightness;
            light.FollowGlitch = FollowGlitch;
            light.FollowMusic = FollowMusic;
        }

        public KeyboardLight Over(KeyboardLight light)
        {
            var shown = new KeyboardLight { OffWithCase = light.OffWithCase, Warmth = light.Warmth, Red = light.Red, Green = light.Green, Blue = light.Blue, DimWhite = light.DimWhite };
            ApplyTo(shown);
            return shown;
        }
    }

    sealed class ThemeMic
    {
        public string Mode = "Colour";
        public string Colour = "#FFFFFF";
        public int Brightness = 100;
        public bool FollowGlitch = true;
        public bool FollowMusic = true;

        public static ThemeMic From(MicLight light) => new ThemeMic { Mode = light.Mode, Colour = light.Colour, Brightness = light.Brightness, FollowGlitch = light.FollowGlitch, FollowMusic = light.FollowMusic };

        public static ThemeMic Parse(string value)
        {
            var look = new JavaScriptSerializer().Deserialize<ThemeMic>(value);
            look.Validate();
            return look;
        }

        public void Validate() => DeviceLook.Check("mic", Mode, new[] { "Off", "Colour", "Case" }, Colour, Brightness);

        public void ApplyTo(MicLight light)
        {
            light.Mode = Mode;
            light.Colour = Colour;
            light.Brightness = Brightness;
            light.FollowGlitch = FollowGlitch;
            light.FollowMusic = FollowMusic;
        }

        public MicLight Over(MicLight light)
        {
            var shown = new MicLight { OffWithCase = light.OffWithCase, Warmth = light.Warmth, Red = light.Red, Green = light.Green, Blue = light.Blue };
            ApplyTo(shown);
            return shown;
        }
    }

    sealed class LightingTheme
    {
        public string Id = "";
        public string Name = "";
        public string Profile = "";
        public bool ChangesCaseScreen = true;
        public string Screen = "Stagehand";
        public string Template = "";
        public string Scene = null;
        public ThemeCooler Cooler = null;
        public List<ThemeFan> Fans = new List<ThemeFan>();
        public ThemeKeyboard Keyboard = null;
        public ThemeMic Mic = null;
    }

    sealed class LightingProfiles
    {
        public string ActiveProfile = "";
        public string ActiveTheme = "";
        public List<LightingProfile> Profiles = new List<LightingProfile>();
        public List<LightingTheme> Themes = new List<LightingTheme>();

        public const string FileName = "lighting.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static LightingProfiles Load()
        {
            return File.Exists(FilePath)
                ? DataFile.Read(FilePath, text => new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<LightingProfiles>(text))
                : new LightingProfiles();
        }

        public void Save() => DataFile.Write(FilePath, new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(this));

        [ScriptIgnore] public LightingProfile Active => Profiles.FirstOrDefault(profile => profile.Id == ActiveProfile && profile.Devices.Count > 0);

        public LightingProfile Find(string id) => Profiles.FirstOrDefault(profile => profile.Id == id) ?? throw new InvalidOperationException("That lighting profile no longer exists.");

        public LightingTheme FindTheme(string id) => Themes.FirstOrDefault(theme => theme.Id == id) ?? throw new InvalidOperationException("That theme no longer exists.");

        public static Color? PrimaryColour(LightingProfile profile)
        {
            var device = profile?.Devices.FirstOrDefault(candidate => candidate.Included);
            if (device == null) return null;
            return profile.EffectOf(device).Colors.Select(colour => (Color)ColorConverter.ConvertFromString(colour))
                .Where(colour => Math.Max(colour.R, Math.Max(colour.G, colour.B)) >= 48).Cast<Color?>().FirstOrDefault();
        }

        public Dictionary<string, object> Library() => new Dictionary<string, object>
        {
            ["profiles"] = Profiles,
            ["themes"] = Themes,
            ["activeProfile"] = ActiveProfile,
            ["activeTheme"] = ActiveTheme
        };

        static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 8);

        static async Task PushAsync(LightingProfile profile, bool lightsOffBlocks = true)
        {
            if (lightsOffBlocks && CaseSwitches.Load().LightsOff) return;
            profile = await WhiteCorrectedAsync(profile);
            var present = new HashSet<string>((await LConnect.LightingDevices()).Select(device => device.Key));
            foreach (var call in LightingPayload.Calls(profile, profile.Devices.Where(device => present.Contains(device.Id)).ToList()))
                await LConnect.Post(LConnect.SetLighting, call);
        }

        public static async Task<Dictionary<string, DeviceWhite>> WhitesAsync(LightingProfile profile)
        {
            var settings = Settings.Load();
            var whites = new Dictionary<string, DeviceWhite>();
            if (profile == null || settings.CaseWhite.Count == 0 && !settings.CalibrateWhite) return whites;
            var openRgb = (await LConnect.OpenRgbDevices()).ToDictionary(device => Convert.ToString(device["devIndex"]));
            foreach (var device in profile.Devices)
                if (WhiteCorrection.For(settings, device.Id, openRgb.TryGetValue(device.Id, out var info) ? info : null) is DeviceWhite white) whites[device.Id] = white;
            return whites;
        }

        static async Task<LightingProfile> WhiteCorrectedAsync(LightingProfile profile)
        {
            var whites = await WhitesAsync(profile);
            if (whites.Count == 0) return profile;
            return new LightingProfile
            {
                Id = profile.Id,
                Name = profile.Name,
                Together = false,
                All = profile.All,
                Devices = profile.Devices.Select(device => WhiteCorrection.Apply(device, profile.EffectOf(device), whites.TryGetValue(device.Id, out var white) ? white : null)).ToList()
            };
        }

        public static async Task<List<DeviceWhite>> WhiteCalibrationAsync()
        {
            var openRgb = (await LConnect.OpenRgbDevices()).ToDictionary(device => Convert.ToString(device["devIndex"]));
            return (await LConnect.LightingDevices()).Select(device => WhiteCorrection.Calibration(device.Key, openRgb.TryGetValue(device.Key, out var info) ? info : null)).Where(white => white != null).ToList();
        }

        public static async Task ShowWhiteAsync()
        {
            var devices = Load().Active?.Devices ?? (await LConnect.LightingDevices()).Select(device => new DeviceLighting { Id = device.Key }).ToList();
            await PushAsync(new LightingProfile { Name = "White", All = new EffectSetting { Effect = 3, Colors = new List<string> { "#FFFFFF" } }, Devices = devices });
        }

        public static async Task RestoreAsync(string saved)
        {
            var active = Load().Active;
            if (active != null) await PushAsync(active, false);
            else await LConnect.Post(LConnect.SetLighting, saved);
        }

        public static async Task<LightingProfiles> ApplyProfileAsync(string id)
        {
            var data = Load();
            var profile = data.Find(id);
            LightingPayload.Validate(profile);
            data.ActiveProfile = id;
            data.Save();
            await PushAsync(profile);
            return data;
        }

        public static async Task<LightingProfiles> CreateProfileAsync(string name, string copyFrom)
        {
            var data = Load();
            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var profile = copyFrom.Length > 0
                ? serializer.Deserialize<LightingProfile>(serializer.Serialize(data.Find(copyFrom)))
                : new LightingProfile { Devices = (await LConnect.LightingDevices()).Select(device => new DeviceLighting { Id = device.Key }).ToList() };
            profile.Id = NewId();
            profile.Name = name;
            LightingPayload.Validate(profile);
            data.Profiles.Add(profile);
            data.Save();
            return await ApplyProfileAsync(profile.Id);
        }

        public static async Task<LightingProfiles> SaveProfileAsync(LightingProfile profile)
        {
            var data = Load();
            LightingPayload.Validate(profile);
            data.Profiles[data.Profiles.IndexOf(data.Find(profile.Id))] = profile;
            data.Save();
            if (data.ActiveProfile == profile.Id) await PushAsync(profile);
            return data;
        }

        public static LightingProfiles DeleteProfile(string id)
        {
            var data = Load();
            data.Profiles.Remove(data.Find(id));
            if (data.ActiveProfile == id) data.ActiveProfile = "";
            foreach (var theme in data.Themes.Where(theme => theme.Profile == id)) theme.Profile = "";
            data.Save();
            return data;
        }

        public static LightingProfiles SaveTheme(LightingTheme theme)
        {
            var data = Load();
            if (string.IsNullOrWhiteSpace(theme.Name)) throw new InvalidOperationException("A theme needs a name.");
            if (theme.Screen != "Stagehand" && theme.Screen != "L-Connect") throw new InvalidOperationException("A theme's screen is Stagehand or L-Connect.");
            if (theme.Cooler != null && !new[] { "2d", "3d", "theme" }.Contains(theme.Cooler.Look)) throw new InvalidOperationException("Unknown cooler look " + theme.Cooler.Look);
            theme.Keyboard?.Validate();
            theme.Mic?.Validate();
            if (theme.Profile.Length > 0) data.Find(theme.Profile);
            if (theme.Id.Length == 0)
            {
                theme.Id = NewId();
                data.Themes.Add(theme);
            }
            else data.Themes[data.Themes.IndexOf(data.FindTheme(theme.Id))] = theme;
            data.Save();
            return data;
        }

        public static LightingProfiles DeleteTheme(string id)
        {
            var data = Load();
            data.Themes.Remove(data.FindTheme(id));
            if (data.ActiveTheme == id) data.ActiveTheme = "";
            data.Save();
            return data;
        }

        public static async Task<LightingProfiles> ApplyThemeAsync(string id, Action<string> step)
        {
            var theme = Load().FindTheme(id);
            if (theme.ChangesCaseScreen)
            {
                step("Setting up the case screen…");
                await ApplyScreenModeAsync(theme);
            }
            if (theme.Profile.Length > 0)
            {
                step("Applying the lighting profile…");
                await ApplyProfileAsync(theme.Profile);
            }
            if (theme.Cooler != null)
            {
                step("Changing the cooler screen…");
                await CaseScreens.ApplyCoolerAsync(theme.Cooler.Look, theme.Cooler.Template);
            }
            foreach (var fan in theme.Fans)
            {
                step("Changing the fan screens…");
                await CaseScreens.ApplyFanTemplateAsync(fan.Hub, fan.Pos, fan.Template, fan.Scope, fan.All);
            }
            if (theme.Keyboard != null || theme.Mic != null)
            {
                step("Setting the keyboard and mic lighting…");
                var settings = Settings.Load();
                theme.Keyboard?.ApplyTo(settings.KeyboardLight);
                theme.Mic?.ApplyTo(settings.MicLight);
                settings.Save();
            }
            var data = Load();
            data.ActiveTheme = id;
            data.Save();
            return data;
        }

        public static async Task<LightingTheme> SnapshotAsync()
        {
            var screen = await ScreenInfoAsync();
            return new LightingTheme
            {
                Profile = Load().Active?.Id ?? "",
                ChangesCaseScreen = screen != null,
                Screen = (string)screen?["mode"] ?? "Stagehand",
                Template = (string)screen?["current"] ?? "",
                Cooler = await CaseScreens.SnapshotCoolerAsync()
            };
        }

        static async Task ApplyScreenModeAsync(LightingTheme theme)
        {
            var standalone = await LConnect.CaseScreen(LConnect.CaseScreenStandalone);
            var display = await LConnect.CaseScreen(LConnect.CaseScreenDisplayMode);
            if (standalone == null && display == null) throw new InvalidOperationException("The 9.2-inch case screen isn't connected.");
            var wantStandalone = theme.Screen == "L-Connect";
            if (wantStandalone == (standalone != null) && !(wantStandalone && theme.Template.Length > 0)) return;
            var switches = CaseSwitches.Load();
            if (wantStandalone != (standalone != null) && switches.ScreensOff && CaseSwitches.Ids(switches.ScreensSwitched).Contains(CaseSwitches.CaseScreen))
                throw new InvalidOperationException("Turn the screens back on before changing the case screen's mode.");
            if (wantStandalone && standalone == null)
            {
                await LConnect.Device(display, "SetSecondaryScreen", "false");
                standalone = await LConnect.WaitForCaseScreen(LConnect.CaseScreenStandalone);
            }
            else if (!wantStandalone && standalone != null)
            {
                await LConnect.Device(standalone, "SetSecondaryScreen", "true");
                await LConnect.WaitForCaseScreen(LConnect.CaseScreenDisplayMode);
            }
            if (wantStandalone && theme.Template.Length > 0) await LConnect.UntilBound(standalone, "ApplyTemplate", new JavaScriptSerializer().Serialize(theme.Template));
        }

        public static async Task<Dictionary<string, object>> ScreenInfoAsync()
        {
            var standalone = await LConnect.CaseScreen(LConnect.CaseScreenStandalone);
            if (standalone == null) return await LConnect.CaseScreen(LConnect.CaseScreenDisplayMode) == null ? null : new Dictionary<string, object> { ["mode"] = "Stagehand", ["templates"] = null, ["current"] = null };
            List<Dictionary<string, object>> templates = null;
            string current = null;
            try
            {
                templates = ((IEnumerable)await LConnect.Device(standalone, "GetTemplates", "")).Cast<Dictionary<string, object>>()
                    .Select(template => new Dictionary<string, object> { ["id"] = template["Id"], ["landscape"] = template["IsLandscape"] }).ToList();
                current = (string)await LConnect.Device(standalone, "GetSelectedTemplateId", "");
            }
            catch (InvalidOperationException)
            {
            }
            return new Dictionary<string, object> { ["mode"] = "L-Connect", ["templates"] = templates, ["current"] = current };
        }
    }
}
