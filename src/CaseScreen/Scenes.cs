using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Stagehand
{
    sealed class Backdrop
    {
        public string Background = "Plain";
        public string MediaPath = "";
        public double MediaZoom = 1;
        public double MediaFocusX = 0.5;
        public double MediaFocusY = 0.5;
        public string WallpaperFile = "";
        public double Blur = 0;
        public double Brightness = 1;
        public double Saturation = 1;
    }

    sealed class WidgetPlacement
    {
        public string Widget = "";
        public double X = 0;
        public double Y = 0;
        public double Width = 0;
        public double Height = 0;
        public double Scale = 1;
        public string AlignX = "";
        public string AlignY = "";
        public bool Tile = false;
    }

    sealed class SceneOptions
    {
        public bool ClockHour24 = true;
        public bool ClockSeconds = false;
        public bool ClockDate = true;
        public string ClockDateStyle = "Full";
        public string ClockWeight = "Light";
        public bool PcCpu = true;
        public bool PcGpu = true;
        public bool PcVram = true;
        public bool PcRam = true;
        public string PcStyle = "Auto";
        public bool PcDetails = true;
        public bool PcHistory = true;
        public bool NetworkDown = true;
        public bool NetworkUp = true;
        public bool NetworkPing = true;
        public bool NetworkHistory = true;
        public double CoverRadius = 18;
        public bool CoverShadow = true;
        public bool CoverTitle = true;
        public bool CoverArtist = true;
        public bool DetailsProgress = true;
        public bool DetailsAlbum = true;
        public bool DetailsTrack = true;
        public bool WeatherCondition = true;
        public bool WeatherRange = true;
        public bool WeatherHourly = true;
        public bool AgentsClaude = true;
        public bool AgentsCodex = true;
        public bool FpsLows = true;
        public bool FpsFrameTime = true;
        public bool FpsHistory = true;
        public bool DrivesSpeed = true;
    }

    sealed class Scene
    {
        public string Id = "";
        public string Name = "";
        public bool UseSharedBackground = true;
        public string Background = "Cover";
        public string MediaPath = "";
        public double MediaZoom = 1;
        public double MediaFocusX = 0.5;
        public double MediaFocusY = 0.5;
        public string WallpaperFile = "";
        public double Blur = 0;
        public double Brightness = 1;
        public double Saturation = 1;
        public string LyricSize = "Inherit";
        public string Layout = "LyricsSide";
        public string[] Widgets = new string[0];
        public WidgetPlacement[] Placements = new WidgetPlacement[0];
        public string Scrim = "Gradient";
        public string Visualizer = "Off";
        public string VisualizerColor = "";
        public double VisualizerOpacity = 1;
        public double VisualizerHeight = 1;
        public string VisualizerPosition = "Bottom";
        public double Dim = 1;
        public string Accent = "";
        public string TextColor = "";
        public bool MirrorLighting = false;
        public bool MirrorGlitch = true;
        public bool MirrorMusic = true;
        public double MirrorIntensity = 0.35;
        public string MirrorLayer = "Behind";
        public string Style = "Default";
        public bool GlassCards = false;
        public SceneOptions Options = new SceneOptions();

        public bool Uses(string widget) => Layout == SceneLayouts.Custom ? Placements.Any(placement => placement.Widget == widget) : Widgets.Contains(widget);

        public Scene WithBackdrop(Backdrop backdrop)
        {
            var copy = (Scene)MemberwiseClone();
            copy.Background = backdrop.Background;
            copy.MediaPath = backdrop.MediaPath;
            copy.MediaZoom = backdrop.MediaZoom;
            copy.MediaFocusX = backdrop.MediaFocusX;
            copy.MediaFocusY = backdrop.MediaFocusY;
            copy.WallpaperFile = backdrop.WallpaperFile;
            copy.Blur = backdrop.Blur;
            copy.Brightness = backdrop.Brightness;
            copy.Saturation = backdrop.Saturation;
            return copy;
        }
    }

    sealed class SlotSpec
    {
        public string Label = "";
        public string Default = "";
        public double Fixed;
        public double Weight = 1;
        public double Gap;
        public double Edge = 72;
        public double MinWidth;
        public bool Tile;
        public bool Line;
        public string AlignX = "";
        public string AlignY = "";
    }

    sealed class LayoutSpec
    {
        public string Id = "";
        public string Name = "";
        public string Scrim = "Gradient";
        public SlotSpec[] Slots = new SlotSpec[0];
    }

    static class SceneWidgets
    {
        public const string Lyrics = "lyrics", Cover = "cover", Details = "details", SongLine = "songline", Clock = "clock", Pc = "pc", Network = "network", Weather = "weather", Agents = "agents", Fps = "fps", Drives = "drives";

        public static readonly KeyValuePair<string, string>[] All =
        {
            new KeyValuePair<string, string>(Lyrics, "Lyrics"),
            new KeyValuePair<string, string>(Cover, "Cover art and title"),
            new KeyValuePair<string, string>(Details, "Song details"),
            new KeyValuePair<string, string>(SongLine, "Song and current line"),
            new KeyValuePair<string, string>(Clock, "Clock and date"),
            new KeyValuePair<string, string>(Pc, "PC stats"),
            new KeyValuePair<string, string>(Network, "Network"),
            new KeyValuePair<string, string>(Weather, "Weather"),
            new KeyValuePair<string, string>(Agents, "Coding agents"),
            new KeyValuePair<string, string>(Fps, "FPS"),
            new KeyValuePair<string, string>(Drives, "Drives")
        };
    }

    static class SceneLayouts
    {
        const double ArtColumn = -1, SideColumn = 384;

        public static readonly LayoutSpec[] All =
        {
            new LayoutSpec
            {
                Id = "Lyrics", Name = "Lyrics",
                Slots = new[]
                {
                    new SlotSpec { Label = "Left", Default = SceneWidgets.Cover, Fixed = ArtColumn, Edge = 48, MinWidth = 1100 },
                    new SlotSpec { Label = "Main", Default = SceneWidgets.Lyrics, Gap = 52 }
                }
            },
            new LayoutSpec
            {
                Id = "LyricsSide", Name = "Lyrics and side panel",
                Slots = new[]
                {
                    new SlotSpec { Label = "Left", Default = SceneWidgets.Cover, Fixed = ArtColumn, Edge = 48, MinWidth = 1100 },
                    new SlotSpec { Label = "Main", Default = SceneWidgets.Lyrics, Gap = 52 },
                    new SlotSpec { Label = "Right", Default = SceneWidgets.Details, Fixed = SideColumn, Gap = 40, Edge = 40, MinWidth = 1450 }
                }
            },
            new LayoutSpec
            {
                Id = "NowPlaying", Name = "Now playing",
                Slots = new[]
                {
                    new SlotSpec { Label = "Left", Default = SceneWidgets.Cover, Fixed = ArtColumn, Edge = 48, MinWidth = 1100 },
                    new SlotSpec { Label = "Main", Default = SceneWidgets.Details, Gap = 52 }
                }
            },
            new LayoutSpec
            {
                Id = "BigClock", Name = "Big clock",
                Slots = new[] { new SlotSpec { Label = "Main", Default = SceneWidgets.Clock } }
            },
            new LayoutSpec
            {
                Id = "ClockStats", Name = "Clock and stats",
                Slots = new[]
                {
                    new SlotSpec { Label = "Left", Default = SceneWidgets.Clock },
                    new SlotSpec { Label = "Right", Default = SceneWidgets.Pc, Weight = 1.6, Gap = 40 }
                }
            },
            new LayoutSpec
            {
                Id = "StatsHud", Name = "Stats HUD", Scrim = "Flat",
                Slots = new[]
                {
                    new SlotSpec { Label = "Time", Default = SceneWidgets.Clock, Edge = 38, Tile = true },
                    new SlotSpec { Label = "Stats", Default = SceneWidgets.Pc, Weight = 4, Edge = 38, Tile = true },
                    new SlotSpec { Label = "Bottom line", Default = SceneWidgets.SongLine, Line = true }
                }
            },
            new LayoutSpec { Id = "BackgroundOnly", Name = "Background only", Scrim = "None" }
        };

        public const string Custom = "Custom";
        public const double BaseWidth = 1920, BaseHeight = 464;

        public static LayoutSpec Find(string id) => All.FirstOrDefault(layout => layout.Id == id) ?? All[0];

        public static string ScrimOf(Scene scene) => scene.Layout == Custom ? scene.Scrim : Find(scene.Layout).Scrim;

        public static string[] Defaults(LayoutSpec layout) => layout.Slots.Select(slot => slot.Default).ToArray();

        public static WidgetPlacement[] Place(Scene scene, double width, double height)
        {
            if (scene.Layout != Custom) return Arrange(Find(scene.Layout), scene.Widgets, width, height);
            double sx = width / BaseWidth, sy = height / BaseHeight;
            return scene.Placements.Select(placement => new WidgetPlacement
            {
                Widget = placement.Widget, X = placement.X * sx, Y = placement.Y * sy, Width = placement.Width * sx, Height = placement.Height * sy,
                Scale = placement.Scale, AlignX = placement.AlignX, AlignY = placement.AlignY, Tile = placement.Tile
            }).ToArray();
        }

        public static WidgetPlacement[] Arrange(LayoutSpec layout, string[] widgets, double width, double height)
        {
            var rects = new Rect?[layout.Slots.Length];
            bool Shown(int slot) => slot < widgets.Length && !string.IsNullOrEmpty(widgets[slot]) && width >= layout.Slots[slot].MinWidth;
            var all = Enumerable.Range(0, rects.Length).Where(Shown).ToList();
            var hasLine = all.Any(slot => layout.Slots[slot].Line);
            var rowTop = hasLine ? 30.0 : 0;
            var rowHeight = hasLine ? height - 110 : height;
            var art = Math.Max(220, Math.Min(560, height - 112));
            double Size(SlotSpec slot) => slot.Fixed < 0 ? art : slot.Fixed;

            var row = all.Where(slot => !layout.Slots[slot].Line).ToList();
            if (row.Count > 0)
            {
                var specs = row.Select(slot => layout.Slots[slot]).ToList();
                var weights = specs.Where(slot => slot.Fixed == 0).Sum(slot => slot.Weight);
                var free = Math.Max(0, width - specs.First().Edge - specs.Last().Edge - specs.Skip(1).Sum(slot => slot.Gap) - specs.Sum(Size));
                var x = specs.First().Edge;
                for (var i = 0; i < row.Count; i++)
                {
                    if (i > 0) x += specs[i].Gap;
                    var slotWidth = specs[i].Fixed == 0 ? free * specs[i].Weight / weights : Size(specs[i]);
                    rects[row[i]] = new Rect(x, rowTop, slotWidth, rowHeight);
                    x += slotWidth;
                }
            }
            foreach (var slot in all.Where(slot => layout.Slots[slot].Line))
                rects[slot] = new Rect(38, height - 80, width - 76, 50);
            return all.Select(slot => new WidgetPlacement
            {
                Widget = widgets[slot], X = rects[slot].Value.X, Y = rects[slot].Value.Y, Width = rects[slot].Value.Width, Height = rects[slot].Value.Height,
                AlignX = layout.Slots[slot].AlignX, AlignY = layout.Slots[slot].AlignY, Tile = layout.Slots[slot].Tile
            }).ToArray();
        }
    }

    static class LayoutMigration
    {
        public static void Apply(Settings settings, Dictionary<string, object> raw)
        {
            if (!raw.TryGetValue("Scenes", out var list) || !(list is System.Collections.ArrayList scenes)) return;
            var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
            for (var i = 0; i < scenes.Count && i < settings.Scenes.Count; i++)
            {
                var source = (Dictionary<string, object>)scenes[i];
                var scene = settings.Scenes[i];
                var options = source.TryGetValue("Options", out var value) && value is Dictionary<string, object> found ? found : new Dictionary<string, object>();
                var clockScale = SceneMigration.Get(options, "ClockScale", 1.0);
                var coverScale = SceneMigration.Get(options, "CoverScale", 1.0);
                var slots = source.TryGetValue("Slots", out var slotList) && slotList != null ? serializer.ConvertToType<SlotSpec[]>(slotList) : new SlotSpec[0];
                var oldCustom = scene.Layout == SceneLayouts.Custom && scene.Placements.Length == 0 && slots.Length > 0;
                if (!oldCustom && clockScale == 1 && coverScale == 1) continue;
                if (scene.Layout != SceneLayouts.Custom || oldCustom)
                {
                    scene.Placements = oldCustom
                        ? SceneLayouts.Arrange(new LayoutSpec { Slots = slots }, scene.Widgets, SceneLayouts.BaseWidth, SceneLayouts.BaseHeight)
                        : SceneLayouts.Place(scene, SceneLayouts.BaseWidth, SceneLayouts.BaseHeight);
                    scene.Scrim = SceneLayouts.ScrimOf(scene);
                    scene.Layout = SceneLayouts.Custom;
                    scene.Widgets = new string[0];
                }
                foreach (var placement in scene.Placements)
                    placement.Scale *= placement.Widget == SceneWidgets.Clock ? clockScale : placement.Widget == SceneWidgets.Cover ? coverScale : 1;
            }
        }
    }

    static class BackdropMigration
    {
        static bool Same(Scene scene, Scene source)
        {
            if (scene.Background != source.Background) return false;
            if (scene.Background == "Media")
                return string.Equals(scene.MediaPath, source.MediaPath, StringComparison.OrdinalIgnoreCase) && scene.MediaZoom == source.MediaZoom
                       && scene.MediaFocusX == source.MediaFocusX && scene.MediaFocusY == source.MediaFocusY;
            return scene.Background != "Wallpaper" || string.Equals(scene.WallpaperFile, source.WallpaperFile, StringComparison.OrdinalIgnoreCase);
        }

        public static void Apply(Settings settings)
        {
            var source = settings.Scenes.FirstOrDefault(scene => scene.Id == settings.SceneIdle) ?? settings.Scenes[0];
            settings.Backdrop = new Backdrop
            {
                Background = source.Background, MediaPath = source.MediaPath, MediaZoom = source.MediaZoom, MediaFocusX = source.MediaFocusX,
                MediaFocusY = source.MediaFocusY, WallpaperFile = source.WallpaperFile
            };
            foreach (var scene in settings.Scenes) scene.UseSharedBackground = Same(scene, source);
            settings.BackdropMigrated = true;
        }
    }

    static class SceneMigration
    {
        public static T Get<T>(Dictionary<string, object> raw, string key, T fallback) =>
            raw.TryGetValue(key, out var value) && value != null ? (T)Convert.ChangeType(value, typeof(T), System.Globalization.CultureInfo.InvariantCulture) : fallback;

        public static void Apply(Settings settings, Dictionary<string, object> raw)
        {
            var path = Get(raw, "IdleBackgroundPath", "");
            var background = path == "" ? "Plain" : "Media";
            var showCover = Get(raw, "ShowCover", true);
            var showStats = Get(raw, "ShowStats", true);
            var pcInPanel = Get(raw, "StatsContent", "Song") == "PC";
            var idlePc = Get(raw, "IdlePcStats", false);

            Scene Media(string id, string name, string layout, string[] widgets, double dim) => new Scene
            {
                Id = id, Name = name, Background = background, MediaPath = path, MediaZoom = Get(raw, "IdleZoom", 1.0),
                MediaFocusX = Get(raw, "IdleFocusX", 0.5), MediaFocusY = Get(raw, "IdleFocusY", 0.5), Layout = layout, Widgets = widgets, Dim = dim
            };

            var music = Media("music", "Music", showStats ? "LyricsSide" : "Lyrics",
                showStats ? new[] { showCover ? SceneWidgets.Cover : "", SceneWidgets.Lyrics, pcInPanel ? SceneWidgets.Pc : SceneWidgets.Details } : new[] { showCover ? SceneWidgets.Cover : "", SceneWidgets.Lyrics }, 1);
            if (Get(raw, "BackgroundStyle", "Cover") == "Cover")
            {
                music.Background = "Cover";
                music.MediaPath = "";
            }
            music.Visualizer = Get(raw, "MusicVisualizer", false) ? Get(raw, "VisualizerStyle", "Bars") : "Off";

            settings.Scenes = new List<Scene>
            {
                music,
                Media("idle", "Idle", idlePc ? "LyricsSide" : "BackgroundOnly", idlePc ? new[] { "", "", SceneWidgets.Pc } : new string[0], 0),
                Media("game", "Gaming", "StatsHud", SceneLayouts.Defaults(SceneLayouts.Find("StatsHud")), 1),
                new Scene { Id = "clock", Name = "Big clock", Background = "Plain", Layout = "BigClock", Widgets = new[] { SceneWidgets.Clock }, Dim = 0 },
                new Scene { Id = "clock-stats", Name = "Clock and stats", Background = "Plain", Layout = "ClockStats", Widgets = new[] { SceneWidgets.Clock, SceneWidgets.Pc }, Dim = 0 }
            };
            settings.SceneMusic = "music";
            settings.SceneIdle = "idle";
        }
    }
}
