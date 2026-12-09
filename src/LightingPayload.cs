using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace Stagehand
{
    sealed class EffectInfo
    {
        public int Id;
        public string Name = "";
        public string[] Colors = new string[0];
        public bool Speed;
        public bool Direction;
        public bool Software = false;
        public bool Amount = false;
        public int DefaultSpeed;
    }

    static class LightingEffects
    {
        public const int Glitch = 1000;

        static EffectInfo Effect(int id, string name, bool speed, bool direction, params string[] colors) =>
            new EffectInfo { Id = id, Name = name, Speed = speed, Direction = direction, DefaultSpeed = id == 5 || id == 8 ? 3 : 4, Colors = colors };

        public static readonly EffectInfo[] All =
        {
            Effect(1, "Rainbow", true, true),
            Effect(2, "Rainbow morph", true, false),
            Effect(3, "Static colour", false, false, "#00D7FF"),
            Effect(4, "Breathing", true, false, "#AA00FF"),
            Effect(6, "Meteor", true, true, "#00D7FF"),
            Effect(5, "Runway", true, false, "#FF0000", "#00FFAA"),
            Effect(8, "Twinkle", true, false),
            Effect(9, "Colour cycle", true, true, "#0000FF", "#FF0000", "#FFFF00"),
            Effect(10, "Cover cycle", true, true, "#0000FF", "#FF0000"),
            Effect(11, "Wave", true, true, "#8600FF"),
            Effect(12, "Meteor shower", true, true, "#FF0080", "#0000E3", "#F9F900", "#00EC00"),
            Effect(16, "Disco", true, true, "#FF0000", "#008000", "#0000FF", "#FFFF00"),
            Effect(21, "Blow up", true, true, "#FF0000", "#008000"),
            Effect(27, "Heartbeat", true, true, "#7B0037", "#FF7DFF"),
            Effect(22, "Warning", true, true, "#FFFF00", "#00FFFF"),
            Effect(29, "Sea flow", true, true, "#000D9B", "#FFFFFF"),
            Effect(30, "Ripple", true, true, "#800036", "#00FFFF"),
            Effect(26, "Echo", true, true, "#000000", "#00FFFF"),
            new EffectInfo { Id = Glitch, Name = "Glitch", Speed = true, Direction = true, Software = true, Amount = true, DefaultSpeed = 3, Colors = new[] { "#00D7FF", "#FF00AA", "#FFFFFF" } }
        };

        public static EffectInfo Find(int id) => All.FirstOrDefault(effect => effect.Id == id) ?? throw new InvalidOperationException("Unknown lighting effect " + id + ".");
    }

    sealed class EffectSetting
    {
        public int Effect = 1;
        public List<string> Colors = new List<string>();
        public int Speed = 4;
        public int Brightness = 5;
        public int Direction = 0;
        public int Amount = 3;
    }

    sealed class DeviceLighting
    {
        public string Id = "";
        public bool Included = true;
        public bool Reverse = false;
        public int Warmth = 0;
        public int Red = 100;
        public int Green = 100;
        public int Blue = 100;
        public EffectSetting Effect = new EffectSetting();
    }

    sealed class LightingProfile
    {
        public string Id = "";
        public string Name = "";
        public bool Together = true;
        public EffectSetting All = new EffectSetting();
        public List<DeviceLighting> Devices = new List<DeviceLighting>();

        public EffectSetting EffectOf(DeviceLighting device) => Together ? All : device.Effect;
    }

    sealed class DeviceWhite
    {
        public string Id = "";
        public int Warmth = 0;
        public int Red = 100;
        public int Green = 100;
        public int Blue = 100;
        WhiteBalance balance;

        [ScriptIgnore] public WhiteBalance Balance => balance ?? (balance = new WhiteBalance(new DeviceLighting { Red = Red, Green = Green, Blue = Blue }, Warmth));
    }

    static class WhiteCorrection
    {
        public static DeviceWhite Calibration(string id, Dictionary<string, object> openRgb)
        {
            if (id.Contains(":")) return new DeviceWhite { Id = id, Warmth = 5, Red = 100, Green = 85, Blue = 90 };
            if (openRgb == null) return null;
            switch (Convert.ToInt32(openRgb["Type"]))
            {
                case 1: return new DeviceWhite { Id = id, Warmth = -40, Red = 55, Green = 40, Blue = 200 };
                case 2: return new DeviceWhite { Id = id, Warmth = -75, Red = 65, Green = 85, Blue = 175 };
            }
            switch ((string)openRgb["Name"])
            {
                case "I/O Cover": return new DeviceWhite { Id = id, Warmth = -5, Red = 80, Green = 100, Blue = 155 };
                case "Chipset Accent": return new DeviceWhite { Id = id, Warmth = -45, Red = 100, Green = 100, Blue = 100 };
                default: return null;
            }
        }

        public static DeviceWhite For(Settings settings, string id, Dictionary<string, object> openRgb) =>
            settings.CaseWhite.Count > 0 ? settings.CaseWhite.FirstOrDefault(white => white.Id == id) : settings.CalibrateWhite ? Calibration(id, openRgb) : null;

        public static Color Correct(DeviceWhite white, Color colour) =>
            white == null ? colour : white.Balance.Apply(colour);

        public static int Warmth(DeviceWhite white, int warmth)
        {
            double[] Ratios(Color colour)
            {
                double peak = Math.Max(colour.R, Math.Max(colour.G, colour.B));
                return new[] { colour.R / peak, colour.G / peak, colour.B / peak };
            }
            var target = Ratios(LightLoop.Correct(null, Correct(white, Colors.White), warmth));
            return Enumerable.Range(-100, 201).OrderBy(candidate => Ratios(LightLoop.Correct(null, Colors.White, candidate)).Select((ratio, channel) => Math.Pow(ratio - target[channel], 2)).Sum()).First();
        }

        public static DeviceLighting Apply(DeviceLighting device, EffectSetting effect, DeviceWhite white)
        {
            var still = effect.Effect == 3 || LightingPayload.IsSoftware(effect);
            return new DeviceLighting
            {
                Id = device.Id,
                Included = device.Included,
                Reverse = device.Reverse,
                Warmth = white == null || still ? device.Warmth : Warmth(white, device.Warmth),
                Red = device.Red,
                Green = device.Green,
                Blue = device.Blue,
                Effect = white == null || !still ? effect : new EffectSetting
                {
                    Effect = effect.Effect,
                    Speed = effect.Speed,
                    Brightness = effect.Brightness,
                    Direction = effect.Direction,
                    Amount = effect.Amount,
                    Colors = effect.Colors.Select(colour => LightingPayload.Hex(Correct(white, (Color)ColorConverter.ConvertFromString(colour)))).ToList()
                }
            };
        }
    }

    static class LightingPayload
    {
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly int[] BrightnessTypes = { 0, 64, 128, 192, 255 };

        public static Dictionary<string, object> ColourJson(Color colour) => new Dictionary<string, object>
        {
            { "A", 255 }, { "R", colour.R }, { "G", colour.G }, { "B", colour.B }, { "ScA", 1 }, { "ScR", colour.ScR }, { "ScG", colour.ScG }, { "ScB", colour.ScB }
        };

        public static bool HasGains(DeviceLighting device) => device.Red != 100 || device.Green != 100 || device.Blue != 100;

        public static Color Adjust(Color colour, DeviceLighting device)
        {
            byte Scale(byte value, int gain) => (byte)Math.Min(255, (int)Math.Round(value * gain / 100.0));
            return Color.FromRgb(Scale(colour.R, device.Red), Scale(colour.G, device.Green), Scale(colour.B, device.Blue));
        }

        public static EffectSetting Effective(LightingProfile profile, DeviceLighting device)
        {
            var setting = profile.EffectOf(device);
            if (!HasGains(device) || setting.Colors.Count == 0) return setting;
            return new EffectSetting
            {
                Effect = setting.Effect,
                Speed = setting.Speed,
                Brightness = setting.Brightness,
                Direction = setting.Direction,
                Amount = setting.Amount,
                Colors = setting.Colors.Select(colour => Hex(Adjust((Color)ColorConverter.ConvertFromString(colour), device))).ToList()
            };
        }

        public static string Hex(Color colour) => "#" + colour.R.ToString("X2") + colour.G.ToString("X2") + colour.B.ToString("X2");

        public static void Validate(LightingProfile profile)
        {
            if (string.IsNullOrWhiteSpace(profile.Name)) throw new InvalidOperationException("A profile needs a name.");
            if (profile.Devices.Select(device => device.Id).Distinct().Count() != profile.Devices.Count || profile.Devices.Any(device => device.Id.Length == 0)) throw new InvalidOperationException("Every device in a profile needs its own id.");
            Validate(profile.All);
            foreach (var device in profile.Devices)
            {
                Validate(device.Effect);
                if (device.Warmth < -100 || device.Warmth > 100) throw new InvalidOperationException("Colour correction goes from -100 to 100.");
                if (new[] { device.Red, device.Green, device.Blue }.Any(gain => gain < 0 || gain > 200)) throw new InvalidOperationException("Red, green and blue go from 0 to 200 percent.");
            }
        }

        static void Validate(EffectSetting setting)
        {
            var info = LightingEffects.Find(setting.Effect);
            if (setting.Colors.Count != info.Colors.Length) throw new InvalidOperationException(info.Name + " takes " + info.Colors.Length + " colours.");
            if (setting.Colors.Any(colour => !Regex.IsMatch(colour, "^#[0-9A-Fa-f]{6}$"))) throw new InvalidOperationException("Colours are written like #RRGGBB.");
            if (setting.Speed < 1 || setting.Speed > 5 || setting.Brightness < 1 || setting.Brightness > 5 || setting.Amount < 1 || setting.Amount > 5) throw new InvalidOperationException("Speed, brightness and glitch amount have 5 steps.");
            if (setting.Direction != 0 && setting.Direction != 1) throw new InvalidOperationException("Direction is 0 or 1.");
        }

        public static bool IsSoftware(EffectSetting setting) => LightingEffects.Find(setting.Effect).Software;

        static EffectSetting Hardware(EffectSetting setting) =>
            IsSoftware(setting) ? new EffectSetting { Effect = 3, Colors = setting.Colors.Take(1).ToList(), Speed = setting.Speed, Brightness = setting.Brightness } : setting;

        public static string Call(List<DeviceLighting> devices, EffectSetting setting, Func<DeviceLighting, bool> selected)
        {
            Validate(setting);
            setting = Hardware(setting);
            var info = LightingEffects.Find(setting.Effect);
            var body = new Dictionary<string, object>
            {
                { "MacList", devices.Select(device => device.Id).ToList() },
                { "LightEffectSet", new Dictionary<string, object>
                    {
                        { "UIEffect", setting.Effect },
                        { "UserColors", setting.Colors.Select(colour => ColourJson((Color)ColorConverter.ConvertFromString(colour))).ToList() },
                        { "SpeedType", 8 - (info.Speed ? setting.Speed : 3) },
                        { "BrightnessType", BrightnessTypes[setting.Brightness - 1] },
                        { "iDir", info.Direction ? setting.Direction : 0 }
                    }
                },
                { "DirectionList", devices.Select(device => device.Reverse ? 1 : 0).ToList() },
                { "ColorTempList", devices.Select(device => device.Warmth).ToList() },
                { "SelectedList", devices.Select(selected).ToList() }
            };
            foreach (var list in new[] { "DirectionList", "ColorTempList", "SelectedList" })
                if (((System.Collections.ICollection)body[list]).Count != devices.Count) throw new InvalidOperationException("The lighting lists must all be as long as the device list.");
            return Json.Serialize(body);
        }

        public static List<string> Calls(LightingProfile profile, List<DeviceLighting> devices) =>
            devices.Where(device => device.Included)
                .GroupBy(device => Json.Serialize(Effective(profile, device)))
                .Select(group => Call(devices, Effective(profile, group.First()), device => group.Contains(device)))
                .ToList();

        public static string Baseline(LightingProfile profile)
        {
            var first = profile.Devices.FirstOrDefault(device => device.Included) ?? profile.Devices[0];
            return Call(profile.Devices, profile.EffectOf(first), device => device.Included);
        }
    }
}
