using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace Stagehand
{
    static class Graphite
    {
        public static readonly Color Paper = Color.FromRgb(0x0C, 0x0C, 0x0E);
        public static readonly Color Surface = Color.FromRgb(0x13, 0x13, 0x16);
        public static readonly Color Ink = Color.FromRgb(0xE8, 0xE8, 0xEA);
        public static readonly Color Muted = Color.FromRgb(0x8B, 0x8B, 0x95);
        public static readonly Color Wip = Color.FromRgb(0xD7, 0xA5, 0x4A);
        public static readonly Color Hot = Color.FromRgb(0xF2, 0x5C, 0x54);
        public static readonly FontFamily Sans = new FontFamily("Segoe UI Variable Display, Segoe UI, Yu Gothic UI, Microsoft YaHei UI, Malgun Gothic");
        public static readonly FontFamily Mono = new FontFamily("JetBrains Mono, Cascadia Mono, Consolas");

        public static SolidColorBrush Brush(Color color, byte alpha = 255)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
            brush.Freeze();
            return brush;
        }

        public static Brush Glass(byte topAlpha, byte bottomAlpha) => new LinearGradientBrush(
            Color.FromArgb(topAlpha, Ink.R, Ink.G, Ink.B), Color.FromArgb(bottomAlpha, Ink.R, Ink.G, Ink.B), new System.Windows.Point(0, 0), new System.Windows.Point(0.4, 1));

        public static System.Windows.Controls.TextBlock Text(double size, Color color, System.Windows.FontWeight weight) => new System.Windows.Controls.TextBlock
        {
            FontFamily = Sans, FontSize = size, FontWeight = weight, Foreground = Brush(color), TextTrimming = System.Windows.TextTrimming.CharacterEllipsis
        };

        public static Color Mix(Color from, Color to, double amount) =>
            Color.FromRgb((byte)(from.R + (to.R - from.R) * amount), (byte)(from.G + (to.G - from.G) * amount), (byte)(from.B + (to.B - from.B) * amount));

        public static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex) || hex[0] != '#' || hex.Length != 7) return fallback;
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch (FormatException)
            {
                return fallback;
            }
        }

        public static string Clock(double seconds) => TimeSpan.FromSeconds(Math.Max(0, Math.Floor(seconds))).ToString(seconds >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

        public static double Settle(double t)
        {
            if (t <= 0) return 0;
            if (t >= 1) return 1;
            double lo = 0, hi = 1, u = t;
            for (int i = 0; i < 24; i++)
            {
                u = (lo + hi) / 2;
                var x = 3 * u * (1 - u) * (1 - u) * 0.2 + 3 * u * u * (1 - u) * 0.2 + u * u * u;
                if (x < t) lo = u; else hi = u;
            }
            return 3 * u * (1 - u) * (1 - u) * 0.8 + 3 * u * u * (1 - u) * 1.0 + u * u * u;
        }
    }

    static class DataFile
    {
        public static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            File.WriteAllText(temp, text, Encoding.UTF8);
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
            else File.Move(temp, path);
        }

        public static T Read<T>(string path, Func<string, T> parse)
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    return parse(File.ReadAllText(path, Encoding.UTF8));
                }
                catch (Exception error) when (error is ArgumentException || error is InvalidOperationException || error is IOException)
                {
                    if (attempt == 0)
                    {
                        System.Threading.Thread.Sleep(100);
                        continue;
                    }
                    if (!File.Exists(path + ".bak")) throw;
                    Log.Write(Path.GetFileName(path) + " is unreadable, using its backup: " + error.Message);
                    return parse(File.ReadAllText(path + ".bak", Encoding.UTF8));
                }
            }
        }
    }

    static class SyncNudges
    {
        public const string FileName = "nudges.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static Dictionary<string, double> Load()
        {
            return File.Exists(FilePath)
                ? DataFile.Read(FilePath, text => new JavaScriptSerializer().Deserialize<Dictionary<string, double>>(text))
                : new Dictionary<string, double>();
        }

        public static void Save(Dictionary<string, double> nudges) => DataFile.Write(FilePath, new JavaScriptSerializer().Serialize(nudges));

        public static void Nudge(string trackKey, double step)
        {
            var nudges = Load();
            nudges.TryGetValue(trackKey, out var current);
            var next = Math.Round((current + step) * 10) / 10;
            if (Math.Abs(next) < 0.001) nudges.Remove(trackKey); else nudges[trackKey] = next;
            Save(nudges);
        }
    }

    static class LyricsStatus
    {
        public const string FileName = "lyrics-status.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static void Save(string trackKey, string status, string source) =>
            DataFile.Write(FilePath, new JavaScriptSerializer().Serialize(new Dictionary<string, string> { { "Key", trackKey }, { "Status", status }, { "Source", source } }));

        public static Dictionary<string, string> Load()
        {
            return File.Exists(FilePath)
                ? DataFile.Read(FilePath, text => new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(text))
                : new Dictionary<string, string> { { "Key", "" }, { "Status", "" }, { "Source", "" } };
        }
    }

    sealed class Settings
    {
        public List<Scene> Scenes = new List<Scene>
        {
            new Scene { Id = "music", Name = "Music", UseSharedBackground = false, Widgets = new[] { SceneWidgets.Cover, SceneWidgets.Lyrics, SceneWidgets.Details } },
            new Scene { Id = "idle", Name = "Idle", Background = "Plain", Layout = "BackgroundOnly", Dim = 0 },
            new Scene { Id = "game", Name = "Gaming", Background = "Plain", Layout = "StatsHud", Widgets = SceneLayouts.Defaults(SceneLayouts.Find("StatsHud")) },
            new Scene { Id = "clock", Name = "Big clock", Background = "Plain", Layout = "BigClock", Widgets = new[] { SceneWidgets.Clock }, Dim = 0 },
            new Scene { Id = "clock-stats", Name = "Clock and stats", Background = "Plain", Layout = "ClockStats", Widgets = new[] { SceneWidgets.Clock, SceneWidgets.Pc }, Dim = 0 }
        };
        public string SceneMusic = "music";
        public string SceneIdle = "idle";
        public string SceneOverride = "";
        public string WeatherCity = "";
        public double WeatherLatitude = 0;
        public double WeatherLongitude = 0;
        public bool WeatherFahrenheit = false;
        public double LyricOffsetSeconds = 0.1;
        public bool KeepSpotifyPatched = true;
        public bool KeepMouseOff = true;
        public int IdleAfterPauseSeconds = 20;
        public string RomanizeMode = "Off";
        public string Highlight = "Lines";
        public string Display = "";
        public string LyricFont = "";
        public string LyricSize = "M";
        public string LyricAlign = "Left";
        public string HighlightColor = "White";
        public string LightsExcluded = "";
        public string ScreensExcluded = "";
        public bool ShowTrayIcon = true;
        public bool SleepLights = true;
        public bool SleepScreens = true;
        public string HotkeyLights = "";
        public string HotkeyScreens = "";
        public string HotkeyAllOff = "";
        public double? MicGainDb = null;
        public List<string> MicHoldDevices = new List<string>();
        public int MicHoldPercent = 100;
        public List<string> SilencedApps = new List<string>();
        public List<string> SilencedOutputs = new List<string>();
        public bool MusicSync = false;
        public string MusicSyncMode = "Spectrum";
        public bool MusicSyncFans = true;
        public bool CalibrateWhite = false;
        public List<DeviceWhite> CaseWhite = new List<DeviceWhite>();
        public MicLight MicLight = new MicLight();
        public KeyboardLight KeyboardLight = new KeyboardLight();
        public string WhitePreview = "";
        public Backdrop Backdrop = new Backdrop();
        public double TransitionSeconds = 0.75;
        public string LyricActiveColor = "";
        public string LyricInactiveColor = "";
        public double LyricLineSpacing = 1;
        public double LyricGlow = 0;
        public double LyricAnimation = 1;
        public int LyricVisibleLines = 5;
        public double MusicSyncSensitivity = 1;
        public double MusicSyncSmoothing = 0.12;
        public double MusicSyncBrightness = 1;
        public string MusicSyncColor = "Default";
        public double MusicSyncFanIntensity = 1;
        public string MusicSyncFanStyle = "Animated";
        public int MusicSyncFanEffect = 0;
        public bool Ambient = false;
        public string AmbientDisplay = "";
        public double AmbientSmoothing = 0.25;
        public double AmbientSaturation = 1.3;
        public double AmbientBrightness = 1;
        public bool KeepWindowsOff = true;
        public int SleepFadeSeconds = 60;
        public List<string> Favourites = new List<string>();

        [ScriptIgnore] public string[] Hotkeys => new[] { HotkeyLights, HotkeyScreens, HotkeyAllOff };

        public static readonly string FilePath = Path.Combine(Log.DataDir, "settings.json");

        public event Action Changed;

        public void CopyFrom(Settings source)
        {
            foreach (var field in typeof(Settings).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
                field.SetValue(this, field.GetValue(source));
        }

        public static Settings Load()
        {
            return File.Exists(FilePath) ? DataFile.Read(FilePath, Parse) : Parse("{}");
        }

        public static Settings Parse(string text) => new JavaScriptSerializer().Deserialize<Settings>(text);

        public Scene Resolve(Scene scene) => scene.UseSharedBackground ? scene.WithBackdrop(Backdrop) : scene;

        public void Save()
        {
            DataFile.Write(FilePath, new JavaScriptSerializer().Serialize(this));
            Changed?.Invoke();
        }

        public void WatchFile(System.Windows.Threading.Dispatcher dispatcher)
        {
            WatchDataFile("settings.json", dispatcher, () =>
            {
                CopyFrom(Load());
                Changed?.Invoke();
            });
        }

        public static void WatchDataFile(string name, System.Windows.Threading.Dispatcher dispatcher, Action reloaded)
        {
            Directory.CreateDirectory(Log.DataDir);
            var reload = new System.Windows.Threading.DispatcherTimer(TimeSpan.FromMilliseconds(150), System.Windows.Threading.DispatcherPriority.Normal, (s, e) =>
            {
                ((System.Windows.Threading.DispatcherTimer)s).Stop();
                reloaded();
            }, dispatcher);
            reload.Stop();
            var watcher = new FileSystemWatcher(Log.DataDir, name) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName };
            FileSystemEventHandler restart = (s, e) => dispatcher.BeginInvoke(new Action(() => { reload.Stop(); reload.Start(); }));
            watcher.Changed += restart;
            watcher.Created += restart;
            watcher.Renamed += (s, e) => restart(s, e);
            watcher.Deleted += restart;
            watcher.EnableRaisingEvents = true;
            watchers.Add(watcher);
        }

        static readonly System.Collections.Generic.List<FileSystemWatcher> watchers = new System.Collections.Generic.List<FileSystemWatcher>();
    }
}
