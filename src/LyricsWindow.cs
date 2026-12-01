using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Stagehand
{
    sealed class WordView
    {
        public LyricWord Word;
        public TextBlock Block;
        public GradientStop LitStart;
        public GradientStop LitEdge;
        public GradientStop DimEdge;
        public TranslateTransform Lift;
    }

    sealed class LineView
    {
        public LyricLine Line;
        public FrameworkElement Element;
        public Border Host;
        public List<WordView> Words = new List<WordView>();
        public Bubble Bubble;
        public BlurEffect Blur;
        public ScaleTransform Scale;
        public double Opacity;
        public double BlurRadius;
        public double Top;
        public double Height;
    }

    sealed class Bubble
    {
        public Border Pill;
        public ScaleTransform Scale;
        public List<Ellipse> Dots = new List<Ellipse>();

        public Bubble(double dotSize)
        {
            Scale = new ScaleTransform(1, 1);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Effect = new DropShadowEffect { Color = Graphite.Ink, BlurRadius = dotSize * 0.9, ShadowDepth = 0, Opacity = 0.55, RenderingBias = RenderingBias.Performance } };
            for (int i = 0; i < 3; i++)
            {
                var dot = new Ellipse { Width = dotSize, Height = dotSize, Fill = Graphite.Brush(Graphite.Ink), Margin = new Thickness(i == 0 ? 0 : dotSize * 0.55, 0, 0, 0), RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform(1, 1) };
                row.Children.Add(dot);
                Dots.Add(dot);
            }
            Pill = new Border
            {
                Child = row,
                CornerRadius = new CornerRadius(dotSize * 1.6),
                Padding = new Thickness(dotSize * 1.25, dotSize * 0.8, dotSize * 1.25, dotSize * 0.8),
                Background = Graphite.Glass(0x1F, 0x08),
                BorderBrush = Graphite.Brush(Graphite.Ink, 0x30),
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Left,
                RenderTransformOrigin = new Point(0.15, 0.5),
                RenderTransform = Scale
            };
        }

        public void Animate(double progress, double now)
        {
            var pop = progress > 0.92 ? (progress - 0.92) / 0.08 : 0;
            var breathe = 1 + 0.035 * Math.Sin(now * 2.6);
            Scale.ScaleX = Scale.ScaleY = breathe * (1 + 0.14 * Graphite.Settle(pop));
            Pill.Opacity = 1 - Graphite.Settle(pop);
            for (int i = 0; i < Dots.Count; i++)
            {
                var lit = Math.Max(0, Math.Min(1, progress * 3.2 - i));
                Dots[i].Opacity = 0.22 + 0.78 * lit;
                var dotScale = (ScaleTransform)Dots[i].RenderTransform;
                dotScale.ScaleX = dotScale.ScaleY = 0.78 + 0.3 * lit + 0.06 * Math.Sin(now * 3.4 + i * 0.7) * lit;
            }
        }
    }

    sealed class FitBox : Decorator
    {
        public double Padding;
        public double MaxScale = 1;
        public bool FitWidth = true;
        public double CacheScale;
        readonly ScaleTransform zoom = new ScaleTransform();
        double cachedAt;

        public void Limit(double maxScale)
        {
            MaxScale = maxScale;
            InvalidateMeasure();
        }

        protected override Size MeasureOverride(Size available)
        {
            Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var natural = Child.DesiredSize;
            var scale = MaxScale;
            if (natural.Height > 0) scale = Math.Min(scale, Math.Max(1, available.Height - 2 * Padding) / natural.Height);
            if (FitWidth && natural.Width > 0) scale = Math.Min(scale, Math.Max(1, available.Width - 2 * Padding) / natural.Width);
            zoom.ScaleX = zoom.ScaleY = scale;
            return new Size(Math.Min(available.Width, natural.Width * scale), Math.Min(available.Height, natural.Height * scale));
        }

        protected override Size ArrangeOverride(Size final)
        {
            var child = (FrameworkElement)Child;
            var scale = zoom.ScaleX;
            var natural = child.DesiredSize;
            var width = child.HorizontalAlignment == HorizontalAlignment.Stretch ? final.Width / scale : Math.Min(natural.Width, final.Width / scale);
            var height = child.VerticalAlignment == VerticalAlignment.Stretch ? final.Height / scale : Math.Min(natural.Height, final.Height / scale);
            var x = (final.Width - width * scale) * (child.HorizontalAlignment == HorizontalAlignment.Left ? 0 : child.HorizontalAlignment == HorizontalAlignment.Right ? 1 : 0.5);
            var y = (final.Height - height * scale) * (child.VerticalAlignment == VerticalAlignment.Top ? 0 : child.VerticalAlignment == VerticalAlignment.Bottom ? 1 : 0.5);
            child.Arrange(new Rect(x, y, width, height));
            child.RenderTransform = zoom;
            if (CacheScale > 0 && cachedAt != CacheScale * scale)
            {
                cachedAt = CacheScale * scale;
                child.CacheMode = new BitmapCache(cachedAt);
            }
            return final;
        }
    }

    sealed class CoverLayer
    {
        public Canvas Canvas;
        public List<Tuple<RotateTransform, ScaleTransform, double, double>> Blobs = new List<Tuple<RotateTransform, ScaleTransform, double, double>>();
    }

    enum LyricsView { Loading, Lines, Instrumental, NotFound }

    sealed class LyricsWindow : Window
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct GlassMargins { public int Left, Right, Top, Bottom; }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref GlassMargins margins);

        const double BaseWidth = 1920, BaseHeight = 464;
        const double ArtLeft = 48;
        const double WordGap = 14;
        const double StatsWidth = 384;
        static readonly Color Dim = Color.FromArgb(0x8C, Graphite.Ink.R, Graphite.Ink.G, Graphite.Ink.B);
        static readonly SceneOptions DefaultOptions = new SceneOptions();
        static readonly Color Soft = Color.FromArgb(0xB4, Graphite.Ink.R, Graphite.Ink.G, Graphite.Ink.B);
        static readonly MeterLook HudLook = new MeterLook { LabelColor = Soft, ValueSize = 64, ValueWeight = FontWeights.Bold, DetailSize = 19, BarHeight = 6 };

        readonly Settings settings;
        readonly NowPlayingWatcher watcher = new NowPlayingWatcher();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly IdleBackground idle = new IdleBackground();
        readonly Grid coverHost = new Grid();
        readonly System.Windows.Shapes.Rectangle tone = new System.Windows.Shapes.Rectangle { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        readonly BlurEffect backgroundBlur = new BlurEffect { RenderingBias = RenderingBias.Performance };
        BitmapSource coverTiny;
        double paintedSaturation = 1;
        UIElement[] detailsProgress;
        FrameworkElement albumRow, trackRow;
        HardwareReading lastReading;
        readonly Grid content = new Grid();
        readonly Grid sceneLayer = new Grid { Opacity = 0 };
        readonly Grid root = new Grid { ClipToBounds = true };
        readonly Viewbox stage = new Viewbox { Stretch = Stretch.Fill };
        readonly System.Windows.Shapes.Rectangle baseFill = new System.Windows.Shapes.Rectangle { Fill = Brushes.Black };
        readonly System.Windows.Shapes.Rectangle scrim = new System.Windows.Shapes.Rectangle();
        readonly ScaleTransform contentScale = new ScaleTransform(0.97, 0.97);
        readonly BlurEffect contentBlur = new BlurEffect { Radius = 16, RenderingBias = RenderingBias.Performance };
        readonly Image artImage = new Image { Stretch = Stretch.UniformToFill };
        readonly Border artFrame = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), BorderBrush = Graphite.Brush(Graphite.Ink, 0x22) };
        readonly Border artShadow = new Border { Child = new Border { CornerRadius = new CornerRadius(18), Background = Brushes.Black, Effect = new DropShadowEffect { BlurRadius = 48, ShadowDepth = 10, Opacity = 0.55, RenderingBias = RenderingBias.Performance } } };
        BitmapCache lineCache = new BitmapCache();
        readonly TextBlock titleText = Text(28, Graphite.Ink, FontWeights.Bold);
        readonly TextBlock artistText = Text(21, Graphite.Muted, FontWeights.Normal);
        readonly Canvas lyricsViewport = new Canvas { ClipToBounds = true };
        readonly Border lyricsHost = new Border();
        readonly StackPanel lyricsStack = new StackPanel();
        readonly TranslateTransform scroll = new TranslateTransform();
        readonly StackPanel emptyState = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        readonly TextBlock emptyTitle = Text(40, Graphite.Ink, FontWeights.SemiBold);
        readonly TextBlock emptyDetail = Text(22, Graphite.Muted, FontWeights.Normal);
        readonly Bubble emptyBubble = new Bubble(16);
        readonly Border statsPanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox detailsHost = new FitBox { Padding = 16 };
        readonly TextBlock sourceText = Text(16, Graphite.Ink, FontWeights.SemiBold);
        readonly TextBlock elapsedText = Text(46, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock remainingText = Text(22, Graphite.Muted, FontWeights.Normal);
        readonly Border progressFill = new Border { Height = 7, CornerRadius = new CornerRadius(3.5), HorizontalAlignment = HorizontalAlignment.Left, Background = Graphite.Brush(Graphite.Ink) };
        readonly TextBlock albumValue = Text(19, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock trackValue = Text(19, Graphite.Ink, FontWeights.Normal);
        readonly List<CoverLayer> coverFading = new List<CoverLayer>();
        readonly Canvas widgetLayer = new Canvas();
        readonly Canvas videoLayer = new Canvas { Opacity = 0 };
        readonly Image videoThumb = new Image { Width = 604, Height = 340, Stretch = Stretch.UniformToFill };
        readonly Border videoThumbBack = new Border { Width = 604, Height = 340, CornerRadius = new CornerRadius(16), Background = Graphite.Brush(Graphite.Surface, 0xB8) };
        readonly Border videoThumbFrame = new Border { Width = 604, Height = 340, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), BorderBrush = Graphite.Brush(Graphite.Ink, 0x22) };
        readonly StackPanel videoDetails = new StackPanel();
        readonly TextBlock videoSource = Text(15, Graphite.Muted, FontWeights.SemiBold);
        readonly TextBlock videoTitle = Text(52, Graphite.Ink, FontWeights.SemiBold);
        readonly TextBlock videoChannel = Text(26, Graphite.Muted, FontWeights.Normal);
        readonly TextBlock videoElapsed = Text(30, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock videoRemaining = Text(20, Graphite.Muted, FontWeights.Normal);
        readonly Border videoProgress = new Border { Height = 8, CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Left, Background = Graphite.Brush(Graphite.Ink) };
        double videoMix;
        static readonly Geometry PlayShape = Geometry.Parse("M4,2 L18,10 L4,18 Z");
        static readonly Geometry PauseShape = Geometry.Parse("M4,2 H8 V18 H4 Z M12,2 H16 V18 H12 Z");
        const double SeekWidth = 420, VolumeWidth = 120;
        readonly Border controls = new Border
        {
            CornerRadius = new CornerRadius(28), Padding = new Thickness(12, 6, 22, 6), Margin = new Thickness(0, 0, 0, 18),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Opacity = 0, Visibility = Visibility.Hidden,
            Background = Graphite.Brush(Graphite.Surface, 0xE0), BorderBrush = Graphite.Brush(Graphite.Ink, 0x30), BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 0, Opacity = 0.5, RenderingBias = RenderingBias.Performance }
        };
        readonly System.Windows.Shapes.Path playGlyph = Glyph(PauseShape, 18);
        readonly Border seekFill = new Border();
        readonly Border volumeFill = new Border();
        readonly StackPanel volumeGroup = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 0, 0) };
        readonly TextBlock controlsElapsed = Text(15, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock controlsRemaining = Text(15, Graphite.Muted, FontWeights.Normal);
        double controlsMix;
        double? scrubbing;
        DateTime volumeReadAt = DateTime.MinValue;
        double designWidth = BaseWidth, designHeight = BaseHeight;
        double lyricsWidth = 1200;
        Color highlight = Graphite.Ink;
        Color paintedHighlight = Graphite.Ink;
        Color coverAccent = Graphite.Ink;
        readonly Visualizer visualizer = new Visualizer { Visibility = Visibility.Hidden };
        AudioSpectrum spectrum;
        double spectrumElapsed;
        readonly Meter clockTile = new Meter("TIME", HudLook);
        readonly Meter[] pcTileMeters = Meters.Create(HudLook);
        readonly System.Windows.Controls.Primitives.UniformGrid pcTiles = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox pcTilesHost = new FitBox();
        readonly Border pcPanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox pcPanelHost = new FitBox { Padding = 16 };
        readonly Meter[] pcMeters = Meters.Create(new MeterLook { LabelColor = Soft });
        readonly FitBox clockTileHost = new FitBox();
        readonly TextBlock clockTime = Text(150, Graphite.Ink, FontWeights.Light), clockDay = Text(34, Graphite.Ink, FontWeights.SemiBold), clockDate = Text(26, Graphite.Muted, FontWeights.Normal);
        readonly StackPanel clockBare = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Effect = TextShadow() };
        readonly FitBox clockHost = new FitBox { Padding = 32 };
        readonly TextBlock weatherLabel = Text(18, Soft, FontWeights.SemiBold), weatherTemperature = Text(120, Graphite.Ink, FontWeights.Light), weatherCondition = Text(34, Graphite.Ink, FontWeights.SemiBold), weatherRange = Text(26, Graphite.Muted, FontWeights.Normal);
        readonly StackPanel weatherBare = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Effect = TextShadow() };
        readonly FitBox weatherHost = new FitBox { Padding = 32 };
        readonly WeatherWatcher weather = new WeatherWatcher();
        readonly TextBlock songLineTitle = Text(21, Graphite.Ink, FontWeights.SemiBold), songLineLyric = Text(21, Graphite.Muted, FontWeights.Normal);
        readonly DockPanel songLine = new DockPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 14, 10, 0) };
        readonly FitBox songLineHost = new FitBox { FitWidth = false };
        readonly DispatcherTimer clockTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        Scene shown;
        WidgetPlacement[] placements = new WidgetPlacement[0];
        Dictionary<string, FrameworkElement[]> widgetElements;
        double lyricsHeight, detailsInner = StatsWidth - 56;
        bool transparent;
        string ruleScene = "";
        string wallpaperFile = "";

        List<LineView> lines = new List<LineView>();
        LyricsView view = LyricsView.Loading;
        LyricsKind lyricsKind = LyricsKind.None;
        List<LyricLine> sourceLines = new List<LyricLine>();
        bool japaneseSong;
        CoverLayer cover;
        TrackInfo track;
        int lyricsRequest;
        SpotifyLyrics spotifyLyrics;
        bool playing;
        DateTime lastPlayingAt = DateTime.MinValue;
        double show, showFrom, showTo, showStart, showDuration = 1;
        double lyricsFade = 1;
        double lastFrame;
        bool layoutDirty, snapLines, blackout;
        Dictionary<string, double> nudges = SyncNudges.Load();
        string loadedBackground;
        int lastElapsedSecond = -1;
        readonly DispatcherTimer steady = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(30) };
        bool animating, smooth, moving;
        double songLineRefreshAt;
        const string FollowsLighting = "Lighting";
        Func<Color?> lightingColour = () => null;
        Func<GlitchMoment> glitchMoment = () => null;
        Func<MusicLights> musicLights = () => null;
        Color? shownLighting;
        readonly DispatcherTimer lightingTick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        readonly DispatcherTimer mirrorTick = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };
        readonly Canvas mirror = new Canvas { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        readonly SolidColorBrush washFill = new SolidColorBrush(), bandFill = new SolidColorBrush(), tearFill = new SolidColorBrush();
        readonly LinearGradientBrush glowFill = new LinearGradientBrush(Colors.Transparent, Colors.Transparent, 90);
        readonly System.Windows.Shapes.Rectangle wash = new System.Windows.Shapes.Rectangle(), band = new System.Windows.Shapes.Rectangle(), tear = new System.Windows.Shapes.Rectangle(), glow = new System.Windows.Shapes.Rectangle();

        public LyricsWindow(Settings settings)
        {
            this.settings = settings;
            Title = "Stagehand";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            ShowActivated = false;
            Background = Brushes.Transparent;
            Width = BaseWidth;
            Height = BaseHeight;

            sceneLayer.Children.Add(idle);
            sceneLayer.Children.Add(coverHost);
            sceneLayer.Children.Add(tone);
            sceneLayer.Children.Add(visualizer);
            sceneLayer.Children.Add(content);
            root.Children.Add(sceneLayer);
            stage.Child = root;
            Content = new Grid { Children = { baseFill, stage } };
            content.RenderTransform = contentScale;
            BuildContent();
            BuildClock();
            BuildWeather();
            BuildSongLine();
            wash.Fill = washFill;
            band.Fill = bandFill;
            tear.Fill = tearFill;
            glow.Fill = glowFill;
            foreach (var shape in new[] { wash, band, tear, glow }) mirror.Children.Add(shape);
            lightingTick.Tick += (s, e) => RefreshLighting();
            mirrorTick.Tick += (s, e) => MirrorFrame();
            clockTick.Tick += (s, e) => UpdateClock();
            weather.Changed += UpdateWeather;
            ApplySettings();
            SizeChanged += (s, e) => { Fit(e.NewSize.Width, e.NewSize.Height); ApplySettings(); };
            settings.Changed += ApplySettings;
            Settings.WatchDataFile(SyncNudges.FileName, Dispatcher, () => nudges = SyncNudges.Load());

            watcher.TrackChanged += OnTrackChanged;
            steady.Tick += OnFrame;
            Loaded += async (s, e) =>
            {
                await watcher.StartAsync();
                var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                poll.Tick += (a, b) => PollPlayback();
                poll.Start();
            };
            SourceInitialized += (s, e) => ScreenPlacement.ApplyWindowStyles(new WindowInteropHelper(this).Handle);
        }

        public event Action WallpaperChanged;

        public string Wallpaper => wallpaperFile;

        public void SetBlackout(bool value)
        {
            blackout = value;
            UpdateBackgroundPlayback();
        }

        public void SetRuleScene(string id) => ruleScene = id;

        public bool ShowsPc => shown != null && shown.Uses(SceneWidgets.Pc);

        SceneOptions Options => shown == null ? DefaultOptions : shown.Options;

        Color LightingAccent => shownLighting is Color colour ? Lighten(colour, 0.45) : coverAccent;

        Color Ink => shown?.TextColor == FollowsLighting ? (shownLighting is Color colour ? Lighten(colour, 0.7) : Graphite.Ink) : Graphite.ParseColor(shown?.TextColor, Graphite.Ink);

        Color ShownAccent => shown?.Accent == FollowsLighting ? LightingAccent : Graphite.ParseColor(shown?.Accent, coverAccent);

        Color VisualizerTint => shown.VisualizerColor == "Cover" ? coverAccent : shown.VisualizerColor == FollowsLighting ? LightingAccent : Graphite.ParseColor(shown.VisualizerColor, ShownAccent);

        Color Highlight => Graphite.ParseColor(settings.LyricActiveColor, settings.HighlightColor == "Cover" ? ShownAccent : settings.HighlightColor == FollowsLighting ? LightingAccent : Ink);

        bool UsesLighting => settings.HighlightColor == FollowsLighting || new[] { shown.Accent, shown.TextColor, shown.VisualizerColor }.Contains(FollowsLighting);

        static Color Lighten(Color colour, double amount)
        {
            byte Lift(byte channel) => (byte)(channel + (255 - channel) * amount);
            return Color.FromRgb(Lift(colour.R), Lift(colour.G), Lift(colour.B));
        }

        public void FollowLighting(Func<Color?> colour, Func<GlitchMoment> glitch, Func<MusicLights> music)
        {
            lightingColour = colour;
            glitchMoment = glitch;
            musicLights = music;
            lightingTick.Start();
        }

        void RefreshLighting()
        {
            if (shown == null) return;
            var colour = lightingColour();
            if (colour != shownLighting)
            {
                shownLighting = colour;
                if (UsesLighting)
                {
                    highlight = Highlight;
                    ApplyInk();
                    ShowHardware();
                    UpdateClock();
                }
            }
            var mirrored = shown.MirrorLighting && !blackout && IsVisible && ((shown.MirrorGlitch && glitchMoment() != null) || (shown.MirrorMusic && musicLights() != null));
            if (mirrored == mirrorTick.IsEnabled) return;
            mirrorTick.IsEnabled = mirrored;
            mirror.Visibility = mirrored ? Visibility.Visible : Visibility.Collapsed;
        }

        void PlaceMirror()
        {
            sceneLayer.Children.Remove(mirror);
            sceneLayer.Children.Insert(shown.MirrorLayer == "Over" ? sceneLayer.Children.Count : sceneLayer.Children.IndexOf(content), mirror);
            var lyrics = PlacementOf(SceneWidgets.Lyrics);
            var whole = new RectangleGeometry(new Rect(0, 0, designWidth, designHeight));
            mirror.Clip = shown.MirrorLayer == "Over" && lyrics != null ? new CombinedGeometry(GeometryCombineMode.Exclude, whole, new RectangleGeometry(new Rect(lyrics.X, lyrics.Y, lyrics.Width, lyrics.Height))) : null;
            wash.Width = tear.Width = glow.Width = designWidth;
            wash.Height = band.Height = designHeight;
            glow.Height = designHeight * 0.45;
            Canvas.SetTop(glow, designHeight * 0.55);
        }

        void MirrorFrame()
        {
            var glitch = shown.MirrorGlitch ? glitchMoment() : null;
            var music = shown.MirrorMusic ? musicLights() : null;
            var strength = shown.MirrorIntensity;
            void Paint(System.Windows.Shapes.Rectangle shape, SolidColorBrush fill, Color? colour, double alpha)
            {
                shape.Visibility = colour == null ? Visibility.Collapsed : Visibility.Visible;
                if (colour is Color shade) fill.Color = Color.FromArgb((byte)(255 * Math.Min(1, alpha * strength)), shade.R, shade.G, shade.B);
            }
            Paint(wash, washFill, glitch?.Flash ?? (glitch != null && glitch.Dark ? Colors.Black : (Color?)null), glitch?.Flash != null ? 0.55 : 0.5);
            Paint(band, bandFill, glitch?.Strobe, 0.5);
            Paint(tear, tearFill, glitch?.Tear, 0.45);
            if (glitch != null)
            {
                Canvas.SetLeft(band, glitch.StrobeFrom * designWidth);
                band.Width = Math.Max(1, (glitch.StrobeTo - glitch.StrobeFrom) * designWidth);
                Canvas.SetLeft(tear, glitch.TearShift * designWidth * 0.3);
                Canvas.SetTop(tear, glitch.TearFrom * designHeight);
                tear.Height = Math.Max(1, (glitch.TearTo - glitch.TearFrom) * designHeight);
            }
            glow.Visibility = music == null ? Visibility.Collapsed : Visibility.Visible;
            if (music == null) return;
            var tint = music.Shade ?? shownLighting ?? coverAccent;
            var level = Math.Round(Math.Min(1, music.BeatLevel) * 40) / 40;
            glowFill.GradientStops[0].Color = Color.FromArgb(0, tint.R, tint.G, tint.B);
            glowFill.GradientStops[1].Color = Color.FromArgb((byte)(255 * Math.Min(1, 0.9 * level * strength)), tint.R, tint.G, tint.B);
        }

        Color Inactive
        {
            get
            {
                var color = Graphite.ParseColor(settings.LyricInactiveColor, Dim);
                return Color.FromArgb(Dim.A, color.R, color.G, color.B);
            }
        }

        public void SetHardware(HardwareReading reading)
        {
            lastReading = reading;
            ShowHardware();
        }

        void ShowHardware()
        {
            if (lastReading == null) return;
            var options = Options;
            var enabled = new[] { options.PcCpu, options.PcGpu, options.PcVram, options.PcRam };
            Meters.Show(pcTileMeters, lastReading, enabled, Ink);
            Meters.Show(pcMeters, lastReading, enabled, Ink);
        }

        public NowPlayingWatcher Player => watcher;

        public Color CoverAccent => coverAccent;

        public Color SceneAccent => ShownAccent;

        public void FadeOutAndExit(Application app)
        {
            var fade = new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(450))
            {
                EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
            };
            fade.Completed += (s, e) => app.Shutdown();
            ((UIElement)Content).BeginAnimation(OpacityProperty, fade);
        }

        static TextBlock Text(double size, Color color, FontWeight weight) => new TextBlock
        {
            FontFamily = Graphite.Sans, FontSize = size, FontWeight = weight, Foreground = Graphite.Brush(color), TextTrimming = TextTrimming.CharacterEllipsis
        };

        void Fit(double width, double height)
        {
            if (width <= 0 || height <= 0) return;
            var scale = Math.Min(width / BaseWidth, height / BaseHeight);
            designWidth = Math.Round(width / scale);
            designHeight = Math.Round(height / scale);
        }

        WidgetPlacement PlacementOf(string widget) => placements.FirstOrDefault(placement => placement.Widget == widget);

        static Rect? RectOf(WidgetPlacement placement) => placement == null ? (Rect?)null : new Rect(placement.X, placement.Y, placement.Width, placement.Height);

        static void PlaceFlat(FrameworkElement host, Rect? rect)
        {
            host.Visibility = rect == null ? Visibility.Collapsed : Visibility.Visible;
            if (rect == null) return;
            host.Width = rect.Value.Width;
            host.Height = rect.Value.Height;
            Canvas.SetLeft(host, rect.Value.X);
            Canvas.SetTop(host, rect.Value.Y);
        }

        static void PlaceFitted(FitBox host, WidgetPlacement placement, double maxScale)
        {
            PlaceFlat(host, RectOf(placement));
            if (placement != null) host.Limit(maxScale * placement.Scale);
        }

        static HorizontalAlignment AlignX(string value, HorizontalAlignment natural) =>
            value == "Start" ? HorizontalAlignment.Left : value == "End" ? HorizontalAlignment.Right : value == "Center" ? HorizontalAlignment.Center : natural;

        static VerticalAlignment AlignY(string value, VerticalAlignment natural) =>
            value == "Start" ? VerticalAlignment.Top : value == "End" ? VerticalAlignment.Bottom : value == "Center" ? VerticalAlignment.Center : natural;

        static void Align(WidgetPlacement placement, FrameworkElement child, HorizontalAlignment x, VerticalAlignment y)
        {
            child.HorizontalAlignment = AlignX(placement?.AlignX, x);
            child.VerticalAlignment = AlignY(placement?.AlignY, y);
        }

        void Relayout()
        {
            root.Width = designWidth;
            root.Height = designHeight;
            contentScale.CenterX = designWidth / 2;
            contentScale.CenterY = designHeight / 2;

            var renderScale = (PresentationSource.FromVisual(this)?.CompositionTarget.TransformToDevice.M11 ?? 1) * (ActualWidth > 0 ? ActualWidth / designWidth : 1);
            lineCache = new BitmapCache(renderScale);
            lyricsHost.CacheMode = visualizer.CacheMode = new BitmapCache(renderScale);
            artShadow.CacheMode = new BitmapCache(renderScale);
            detailsHost.CacheScale = pcPanelHost.CacheScale = renderScale;

            var showThumb = designWidth >= 1300;
            foreach (var element in new FrameworkElement[] { videoThumbBack, videoThumb, videoThumbFrame })
            {
                element.Visibility = showThumb ? Visibility.Visible : Visibility.Collapsed;
                Canvas.SetLeft(element, 64);
                Canvas.SetTop(element, (designHeight - 340) / 2);
            }
            Canvas.SetLeft(videoDetails, showThumb ? 720 : 72);
            videoDetails.Width = designWidth - (showThumb ? 720 : 72) - 80;
            if (shown != null) PlaceWidgets();
            layoutDirty = true;
        }

        void PlaceWidgets()
        {
            var options = shown.Options;
            placements = SceneLayouts.Place(shown, designWidth, designHeight);
            for (var i = 0; i < placements.Length; i++)
                foreach (var element in widgetElements[placements[i].Widget]) Panel.SetZIndex(element, i);
            UpdateClock();
            UpdateWeather();

            var cover = PlacementOf(SceneWidgets.Cover);
            var artSize = cover == null ? 0 : Math.Max(0, Math.Min(Math.Min(cover.Width, cover.Height - 80), Math.Min(cover.Width, Math.Max(220, Math.Min(560, cover.Height - 112))) * cover.Scale));
            var artLeft = cover == null ? 0 : cover.AlignX == "Start" ? cover.X : cover.AlignX == "End" ? cover.X + cover.Width - artSize : cover.X + (cover.Width - artSize) / 2;
            var artTop = cover == null ? 0 : cover.AlignY == "Start" ? cover.Y : cover.AlignY == "End" ? cover.Y + cover.Height - artSize - 80 : cover.Y + (cover.Height - artSize - 80) / 2;
            foreach (var element in new FrameworkElement[] { artShadow, artImage, artFrame })
            {
                element.Width = element.Height = artSize;
                element.Visibility = cover == null ? Visibility.Collapsed : Visibility.Visible;
                Canvas.SetLeft(element, artLeft);
                Canvas.SetTop(element, artTop);
            }
            if (!options.CoverShadow) artShadow.Visibility = Visibility.Collapsed;
            ((Border)artShadow.Child).CornerRadius = artFrame.CornerRadius = new CornerRadius(options.CoverRadius);
            artImage.Clip = new RectangleGeometry(new Rect(0, 0, artSize, artSize), options.CoverRadius, options.CoverRadius);
            titleText.Width = artistText.Width = artSize;
            titleText.Visibility = cover == null || !options.CoverTitle ? Visibility.Collapsed : Visibility.Visible;
            artistText.Visibility = cover == null || !options.CoverArtist ? Visibility.Collapsed : Visibility.Visible;
            Canvas.SetLeft(titleText, artLeft);
            Canvas.SetTop(titleText, artTop + artSize + 12);
            Canvas.SetLeft(artistText, artLeft);
            Canvas.SetTop(artistText, artTop + artSize + (options.CoverTitle ? 50 : 12));

            var lyrics = PlacementOf(SceneWidgets.Lyrics);
            lyricsHost.Visibility = lyrics == null ? Visibility.Collapsed : Visibility.Visible;
            if (lyrics != null)
            {
                lyricsWidth = lyrics.Width;
                lyricsHeight = lyrics.Height;
                Canvas.SetLeft(lyricsHost, lyrics.X);
                Canvas.SetTop(lyricsHost, lyrics.Y);
                lyricsViewport.Width = lyricsStack.Width = emptyState.Width = lyricsWidth;
                lyricsViewport.Height = lyricsHeight;
                ((LinearGradientBrush)lyricsViewport.OpacityMask).EndPoint = new Point(0, lyricsHeight);
            }

            var details = PlacementOf(SceneWidgets.Details);
            foreach (var part in detailsProgress) part.Visibility = options.DetailsProgress ? Visibility.Visible : Visibility.Collapsed;
            albumRow.Visibility = options.DetailsAlbum ? Visibility.Visible : Visibility.Collapsed;
            trackRow.Visibility = options.DetailsTrack ? Visibility.Visible : Visibility.Collapsed;
            statsPanel.Width = details == null ? StatsWidth : Math.Max(StatsWidth, Math.Min(640, details.Width));
            detailsInner = statsPanel.Width - 56;
            albumValue.MaxWidth = trackValue.MaxWidth = detailsInner - 100;
            Align(details, statsPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(detailsHost, details, 1);

            var pc = PlacementOf(SceneWidgets.Pc);
            var tiles = pc != null && (options.PcStyle == "Tiles" || (options.PcStyle != "Bars" && options.PcStyle != "Compact" && pc.Width / pc.Height >= 1.8));
            foreach (var meter in pcMeters) meter.Compact = options.PcStyle == "Compact";
            foreach (var meter in pcMeters.Concat(pcTileMeters)) meter.Details = options.PcDetails;
            ShowHardware();
            PlaceFitted(pcTilesHost, tiles ? pc : null, 1);
            Align(pc, pcPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(pcPanelHost, tiles ? null : pc, 1);

            var clock = PlacementOf(SceneWidgets.Clock);
            var clockInTile = clock != null && clock.Tile;
            PlaceFitted(clockTileHost, clockInTile ? clock : null, 1);
            Align(clock, clockBare, HorizontalAlignment.Center, VerticalAlignment.Center);
            Align(PlacementOf(SceneWidgets.Weather), weatherBare, HorizontalAlignment.Center, VerticalAlignment.Center);
            Align(PlacementOf(SceneWidgets.SongLine), songLine, HorizontalAlignment.Stretch, VerticalAlignment.Bottom);
            PlaceFitted(clockHost, clockInTile ? null : clock, 2);
            PlaceFitted(weatherHost, PlacementOf(SceneWidgets.Weather), 1.6);
            PlaceFitted(songLineHost, PlacementOf(SceneWidgets.SongLine), 1);

            var scrimStyle = SceneLayouts.ScrimOf(shown);
            scrim.Visibility = scrimStyle == "None" || shown.Dim <= 0 ? Visibility.Collapsed : Visibility.Visible;
            byte Alpha(double value) => (byte)Math.Min(255, value * shown.Dim);
            scrim.Fill = scrimStyle == "Flat"
                ? Graphite.Brush(Graphite.Paper, Alpha(0xA0))
                : new LinearGradientBrush(new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb(Alpha(185), Graphite.Paper.R, Graphite.Paper.G, Graphite.Paper.B), 0),
                    new GradientStop(Color.FromArgb(Alpha(120), Graphite.Paper.R, Graphite.Paper.G, Graphite.Paper.B), 0.32),
                    new GradientStop(Color.FromArgb(Alpha(120), Graphite.Paper.R, Graphite.Paper.G, Graphite.Paper.B), 0.75),
                    new GradientStop(Color.FromArgb(Alpha(175), Graphite.Paper.R, Graphite.Paper.G, Graphite.Paper.B), 1)
                }, new Point(0, 0), new Point(1, 0));
        }

        void BuildContent()
        {
            content.Children.Add(scrim);

            content.Children.Add(widgetLayer);

            RenderOptions.SetBitmapScalingMode(artImage, BitmapScalingMode.HighQuality);
            widgetLayer.Children.Add(artShadow);
            widgetLayer.Children.Add(artImage);
            widgetLayer.Children.Add(artFrame);
            widgetLayer.Children.Add(titleText);
            widgetLayer.Children.Add(artistText);

            lyricsViewport.OpacityMask = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Colors.Transparent, 0),
                new GradientStop(Colors.Black, 0.18),
                new GradientStop(Colors.Black, 0.82),
                new GradientStop(Colors.Transparent, 1)
            }, new Point(0, 0), new Point(0, BaseHeight)) { MappingMode = BrushMappingMode.Absolute };
            lyricsStack.RenderTransform = scroll;
            lyricsViewport.Children.Add(lyricsStack);
            emptyState.Children.Add(emptyBubble.Pill);
            emptyBubble.Pill.Margin = new Thickness(0, 0, 0, 22);
            emptyState.Children.Add(emptyTitle);
            emptyState.Children.Add(emptyDetail);
            emptyDetail.Margin = new Thickness(0, 8, 0, 0);
            lyricsViewport.Children.Add(emptyState);
            lyricsHost.Child = lyricsViewport;
            widgetLayer.Children.Add(lyricsHost);

            BuildStats();
            BuildPcPanel();
            foreach (var host in new[] { detailsHost, pcPanelHost, pcTilesHost, clockTileHost, clockHost, weatherHost, songLineHost })
            {
                host.IsHitTestVisible = false;
                widgetLayer.Children.Add(host);
            }
            widgetElements = new Dictionary<string, FrameworkElement[]>
            {
                [SceneWidgets.Lyrics] = new FrameworkElement[] { lyricsHost },
                [SceneWidgets.Cover] = new FrameworkElement[] { artShadow, artImage, artFrame, titleText, artistText },
                [SceneWidgets.Details] = new FrameworkElement[] { detailsHost },
                [SceneWidgets.SongLine] = new FrameworkElement[] { songLineHost },
                [SceneWidgets.Clock] = new FrameworkElement[] { clockHost, clockTileHost },
                [SceneWidgets.Pc] = new FrameworkElement[] { pcPanelHost, pcTilesHost },
                [SceneWidgets.Weather] = new FrameworkElement[] { weatherHost }
            };

            content.Children.Add(videoLayer);
            BuildVideo();
            BuildControls();
            content.Children.Add(controls);
        }

        double LyricTime(double position) => position + settings.LyricOffsetSeconds + (track != null && nudges.TryGetValue(track.Key, out var nudge) ? nudge : 0);

        void BuildControls()
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(ControlButton(Glyph(Geometry.Parse("M3,2 H6 V18 H3 Z M18,2 V18 L7,10 Z"), 16), () => watcher.Previous()));
            row.Children.Add(ControlButton(playGlyph, () => watcher.TogglePlayPause()));
            row.Children.Add(ControlButton(Glyph(Geometry.Parse("M2,2 L13,10 L2,18 Z M14,2 H17 V18 H14 Z"), 16), () => watcher.Next()));
            controlsElapsed.FontFamily = controlsRemaining.FontFamily = Graphite.Mono;
            controlsElapsed.Width = controlsRemaining.Width = 64;
            controlsElapsed.TextAlignment = TextAlignment.Right;
            controlsElapsed.Margin = new Thickness(10, 0, 12, 0);
            controlsRemaining.Margin = new Thickness(12, 0, 0, 0);
            controlsElapsed.VerticalAlignment = controlsRemaining.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(controlsElapsed);
            row.Children.Add(Bar(SeekWidth, seekFill, fraction => scrubbing = fraction, fraction =>
            {
                scrubbing = null;
                if (track != null && track.DurationSeconds > 0) watcher.Seek(fraction * track.DurationSeconds);
            }));
            row.Children.Add(controlsRemaining);
            var speaker = Glyph(Geometry.Parse("M2,7 H6 L11,3 V17 L6,13 H2 Z"), 16);
            speaker.Margin = new Thickness(0, 0, 10, 0);
            volumeGroup.Children.Add(speaker);
            volumeGroup.Children.Add(Bar(VolumeWidth, volumeFill, fraction =>
            {
                volumeFill.Width = VolumeWidth * fraction;
                AppVolume.Set(watcher.AppId, fraction);
            }, fraction => { }));
            row.Children.Add(volumeGroup);
            controls.Child = row;
        }

        static System.Windows.Shapes.Path Glyph(Geometry shape, double size) => new System.Windows.Shapes.Path
        {
            Data = shape, Fill = Graphite.Brush(Graphite.Ink), Stretch = Stretch.Uniform, Width = size, Height = size,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };

        static FrameworkElement ControlButton(System.Windows.Shapes.Path glyph, Action click)
        {
            var button = new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(22), Background = Brushes.Transparent, Child = glyph, Cursor = Cursors.Hand };
            button.MouseEnter += (s, e) => button.Background = Graphite.Brush(Graphite.Ink, 0x22);
            button.MouseLeave += (s, e) => button.Background = Brushes.Transparent;
            button.MouseLeftButtonUp += (s, e) => click();
            return button;
        }

        static FrameworkElement Bar(double width, Border fill, Action<double> moving, Action<double> released)
        {
            var bar = new Grid { Width = width, Height = 24, Background = Brushes.Transparent, Cursor = Cursors.Hand, VerticalAlignment = VerticalAlignment.Center };
            bar.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(3), Background = Graphite.Brush(Graphite.Ink, 0x30) });
            fill.Height = 6;
            fill.CornerRadius = new CornerRadius(3);
            fill.HorizontalAlignment = HorizontalAlignment.Left;
            fill.Background = Graphite.Brush(Graphite.Ink);
            bar.Children.Add(fill);
            double At(MouseEventArgs e) => Clamp(e.GetPosition(bar).X / width);
            bar.MouseLeftButtonDown += (s, e) => { bar.CaptureMouse(); moving(At(e)); };
            bar.MouseMove += (s, e) => { if (bar.IsMouseCaptured) moving(At(e)); };
            bar.MouseLeftButtonUp += (s, e) =>
            {
                if (!bar.IsMouseCaptured) return;
                bar.ReleaseMouseCapture();
                released(At(e));
            };
            return bar;
        }

        void BuildVideo()
        {
            videoThumb.Clip = new RectangleGeometry(new Rect(0, 0, 604, 340), 16, 16);
            RenderOptions.SetBitmapScalingMode(videoThumb, BitmapScalingMode.HighQuality);
            videoLayer.Children.Add(videoThumbBack);
            videoLayer.Children.Add(videoThumb);
            videoLayer.Children.Add(videoThumbFrame);

            videoTitle.TextWrapping = TextWrapping.Wrap;
            videoTitle.MaxHeight = 142;
            videoTitle.Margin = new Thickness(0, 12, 0, 0);
            videoChannel.Margin = new Thickness(0, 10, 0, 0);
            videoDetails.Children.Add(videoSource);
            videoDetails.Children.Add(videoTitle);
            videoDetails.Children.Add(videoChannel);
            AddProgress(videoDetails, videoElapsed, videoRemaining, videoProgress, new Thickness(0, 34, 0, 0), new Thickness(0, 12, 0, 0));
            videoLayer.Children.Add(videoDetails);
        }

        static void AddProgress(StackPanel stack, TextBlock elapsed, TextBlock remaining, Border fill, Thickness timesMargin, Thickness barMargin)
        {
            var times = new DockPanel { LastChildFill = false, Margin = timesMargin };
            elapsed.FontFamily = remaining.FontFamily = Graphite.Mono;
            remaining.VerticalAlignment = VerticalAlignment.Bottom;
            remaining.Margin = new Thickness(0, 0, 0, 5);
            DockPanel.SetDock(elapsed, Dock.Left);
            DockPanel.SetDock(remaining, Dock.Right);
            times.Children.Add(elapsed);
            times.Children.Add(remaining);
            stack.Children.Add(times);
            var bar = new Grid { Height = fill.Height, Margin = barMargin };
            bar.Children.Add(new Border { CornerRadius = fill.CornerRadius, Background = Graphite.Brush(Graphite.Ink, 0x26) });
            bar.Children.Add(fill);
            stack.Children.Add(bar);
        }

        void BuildStats()
        {
            var stack = new StackPanel { Effect = TextShadow() };
            var header = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 0, 0, 20) };
            var label = Text(15, Soft, FontWeights.SemiBold);
            label.Text = "NOW PLAYING";
            DockPanel.SetDock(label, Dock.Left);
            DockPanel.SetDock(sourceText, Dock.Right);
            header.Children.Add(label);
            header.Children.Add(sourceText);
            stack.Children.Add(header);

            AddProgress(stack, elapsedText, remainingText, progressFill, new Thickness(0), new Thickness(0, 12, 0, 20));
            detailsProgress = new[] { stack.Children[stack.Children.Count - 2], stack.Children[stack.Children.Count - 1] };

            stack.Children.Add(albumRow = StatRow("ALBUM", albumValue));
            stack.Children.Add(trackRow = StatRow("TRACK", trackValue));

            FillPanel(statsPanel, stack, 12);
            detailsHost.Child = statsPanel;
        }

        static DropShadowEffect TextShadow() => new DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 0, Opacity = 0.8, RenderingBias = RenderingBias.Performance };

        static void FillPanel(Border panel, UIElement child, double bottomPadding)
        {
            panel.Child = child;
            panel.Width = StatsWidth;
            panel.Padding = new Thickness(28, 24, 28, bottomPadding);
            panel.CornerRadius = new CornerRadius(18);
            panel.Background = Graphite.Glass(0x1C, 0x06);
            panel.BorderBrush = Graphite.Brush(Graphite.Ink, 0x2A);
            panel.BorderThickness = new Thickness(1);
        }

        void BuildPcPanel()
        {
            var label = Text(15, Soft, FontWeights.SemiBold);
            label.Text = "THIS PC";
            label.Margin = new Thickness(0, 0, 0, 16);
            var stack = new StackPanel { Children = { label }, Effect = TextShadow() };
            foreach (var meter in pcMeters)
            {
                var row = meter.Row();
                row.Margin = new Thickness(0, 0, 0, 16);
                stack.Children.Add(row);
            }
            FillPanel(pcPanel, stack, 8);
            pcPanelHost.Child = pcPanel;
            foreach (var meter in pcTileMeters) pcTiles.Children.Add(meter.Tile(Graphite.Glass(0x1C, 0x06), Graphite.Brush(Graphite.Ink, 0x2A)));
            pcTilesHost.Child = pcTiles;
        }

        void BuildClock()
        {
            clockTime.TextTrimming = TextTrimming.None;
            clockTime.HorizontalAlignment = clockDay.HorizontalAlignment = clockDate.HorizontalAlignment = HorizontalAlignment.Center;
            clockDay.Margin = new Thickness(0, 0, 0, 2);
            foreach (var text in new[] { clockTime, clockDay, clockDate }) clockBare.Children.Add(text);
            clockHost.Child = clockBare;
            clockTileHost.Child = new Grid { VerticalAlignment = VerticalAlignment.Center, Children = { clockTile.Tile(Graphite.Glass(0x1C, 0x06), Graphite.Brush(Graphite.Ink, 0x2A)) } };
        }

        void UpdateClock()
        {
            var now = DateTime.Now;
            var options = Options;
            clockTime.Text = now.ToString(options.ClockHour24 ? (options.ClockSeconds ? "HH:mm:ss" : "HH:mm") : (options.ClockSeconds ? "h:mm:ss tt" : "h:mm tt"));
            clockDay.Text = now.ToString(options.ClockDateStyle == "Short" ? "ddd" : "dddd");
            clockDate.Text = now.ToString(options.ClockDateStyle == "Short" ? "d MMM" : options.ClockDateStyle == "Numeric" ? "d" : "d MMMM");
            clockDay.Visibility = clockDate.Visibility = options.ClockDate ? Visibility.Visible : Visibility.Collapsed;
            var weight = options.ClockWeight == "Bold" ? FontWeights.Bold : options.ClockWeight == "Regular" ? FontWeights.Normal : FontWeights.Light;
            clockTime.FontWeight = weight;
            clockTile.Value.FontWeight = options.ClockWeight == "Light" ? HudLook.ValueWeight : weight;
            clockTile.Set(clockTime.Text, options.ClockDate ? clockDay.Text : null, options.ClockDate ? clockDate.Text : null, null, Ink);
        }

        void BuildWeather()
        {
            foreach (var text in new[] { weatherLabel, weatherTemperature, weatherCondition, weatherRange })
            {
                text.TextTrimming = TextTrimming.None;
                text.HorizontalAlignment = HorizontalAlignment.Center;
                weatherBare.Children.Add(text);
            }
            weatherHost.Child = weatherBare;
            UpdateWeather();
        }

        void UpdateWeather()
        {
            var reading = weather.Current;
            weatherCondition.Visibility = Options.WeatherCondition ? Visibility.Visible : Visibility.Collapsed;
            weatherRange.Visibility = Options.WeatherRange ? Visibility.Visible : Visibility.Collapsed;
            weatherLabel.Text = string.IsNullOrEmpty(settings.WeatherCity) ? "WEATHER" : settings.WeatherCity.ToUpperInvariant();
            if (reading == null)
            {
                weatherTemperature.Text = "—";
                weatherCondition.Text = string.IsNullOrEmpty(settings.WeatherCity) ? "Choose a city in Stagehand" : "Loading…";
                weatherRange.Text = "";
                return;
            }
            string Degrees(double celsius) => Math.Round(settings.WeatherFahrenheit ? celsius * 9 / 5 + 32 : celsius) + "°";
            weatherTemperature.Text = Degrees(reading.Temperature);
            weatherCondition.Text = reading.Condition;
            weatherRange.Text = "H " + Degrees(reading.High) + "   L " + Degrees(reading.Low);
        }

        void BuildSongLine()
        {
            songLineLyric.Margin = new Thickness(18, 0, 0, 0);
            songLine.Children.Add(songLineTitle);
            songLine.Children.Add(songLineLyric);
            songLineHost.Child = songLine;
        }

        void UpdateSongLine(bool active)
        {
            songLine.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            if (!active) return;
            songLineTitle.Text = track.Title + "  ·  " + track.Artist;
            var t = LyricTime(watcher.Predict());
            var line = lyricsKind == LyricsKind.Synced ? sourceLines.LastOrDefault(l => l.Start <= t) : null;
            songLineLyric.Text = line == null || line.IsGap ? "" : string.Concat(line.Words.Select(w => w.Text)).Trim();
        }

        static FrameworkElement StatRow(string name, TextBlock value)
        {
            var row = new DockPanel { LastChildFill = false };
            var label = Text(15, Soft, FontWeights.SemiBold);
            label.Text = name;
            label.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(label, Dock.Left);
            row.Children.Add(label);
            DockPanel.SetDock(value, Dock.Right);
            row.Children.Add(value);
            return new Border { Child = row, BorderThickness = new Thickness(0, 1, 0, 0), BorderBrush = Graphite.Brush(Graphite.Ink, 0x1F), Padding = new Thickness(0, 13, 0, 13) };
        }

        Scene FindScene(string id) => settings.Resolve(settings.Scenes.FirstOrDefault(scene => scene.Id == id) ?? settings.Scenes[0]);

        Scene PickScene() => FindScene(settings.SceneOverride != "" ? settings.SceneOverride : ruleScene != "" ? ruleScene : Active ? settings.SceneMusic : settings.SceneIdle);

        void ApplySettings()
        {
            var font = LyricFont;
            foreach (var text in new[] { titleText, artistText, emptyTitle, emptyDetail, videoTitle, videoChannel }) text.FontFamily = font;
            if (shown != null) shown = FindScene(shown.Id);
            ShowScene();
            ScreenPlacement.CursorGuardEnabled = settings.KeepMouseOff;
            ScreenPlacement.WindowGuardEnabled = settings.KeepWindowsOff;
            ScreenPlacement.PreferredDisplay = settings.Display;
        }

        void ShowScene()
        {
            Relayout();
            if (shown != null) ApplyBackground();
            if (sourceLines.Count > 0) BuildLines(sourceLines);
        }

        void ApplyBackground()
        {
            highlight = Highlight;
            var wallpaper = shown.Background == "Wallpaper" && shown.WallpaperFile != "";
            var media = shown.Background == "Media" ? shown.MediaPath : "";
            if (media != loadedBackground)
            {
                loadedBackground = media;
                idle.Load(media);
            }
            idle.Frame(shown.MediaZoom, shown.MediaFocusX, shown.MediaFocusY);
            idle.Visibility = wallpaper ? Visibility.Hidden : Visibility.Visible;
            coverHost.Visibility = shown.Background == "Cover" ? Visibility.Visible : Visibility.Hidden;
            backgroundBlur.Radius = shown.Blur;
            idle.Effect = coverHost.Effect = shown.Blur > 0 ? backgroundBlur : null;
            idle.Margin = coverHost.Margin = new Thickness(-shown.Blur * 2);
            tone.Visibility = shown.Brightness == 1 ? Visibility.Collapsed : Visibility.Visible;
            tone.Fill = shown.Brightness < 1 ? Graphite.Brush(Colors.Black, (byte)(255 * (1 - shown.Brightness))) : Graphite.Brush(Colors.White, (byte)Math.Min(255, 127 * (shown.Brightness - 1)));
            if (coverTiny != null && shown.Saturation != paintedSaturation)
            {
                paintedSaturation = shown.Saturation;
                SwapCover(Saturate(coverTiny, paintedSaturation));
            }
            ApplyVisualizerLook();
            ApplyInk();
            PlaceMirror();
            UpdateBackgroundPlayback();
            if (wallpaper) ShowThroughToDesktop();
            var file = wallpaper ? shown.WallpaperFile : "";
            if (file != wallpaperFile)
            {
                wallpaperFile = file;
                WallpaperChanged?.Invoke();
            }

            UpdateClock();
            clockTick.IsEnabled = shown.Uses(SceneWidgets.Clock);
            if (shown.Uses(SceneWidgets.Weather) && !string.IsNullOrEmpty(settings.WeatherCity)) weather.Start(settings.WeatherLatitude, settings.WeatherLongitude);
            else weather.Stop();
            UpdateWeather();
        }

        void ApplyVisualizerLook()
        {
            visualizer.Opacity = shown.VisualizerOpacity;
            var height = shown.VisualizerHeight;
            visualizer.RenderTransform = shown.VisualizerPosition == "Top"
                ? new TransformGroup { Children = { new ScaleTransform(1, -height), new TranslateTransform(0, height * designHeight) } }
                : height == 1 ? null : new ScaleTransform(1, height, 0, designHeight);
        }

        void ApplyInk()
        {
            var brush = Graphite.Brush(Ink);
            foreach (var text in new[] { titleText, sourceText, elapsedText, albumValue, trackValue, clockTime, clockDay, weatherTemperature, weatherCondition, songLineTitle }) text.Foreground = brush;
        }

        static BitmapSource Saturate(BitmapSource tiny, double saturation)
        {
            if (saturation == 1) return tiny;
            var pixels = new FormatConvertedBitmap(tiny, PixelFormats.Bgra32, null, 0);
            var bytes = new byte[pixels.PixelWidth * pixels.PixelHeight * 4];
            pixels.CopyPixels(bytes, pixels.PixelWidth * 4, 0);
            for (var i = 0; i < bytes.Length; i += 4)
            {
                var gray = 0.114 * bytes[i] + 0.587 * bytes[i + 1] + 0.299 * bytes[i + 2];
                for (var channel = 0; channel < 3; channel++) bytes[i + channel] = (byte)Math.Max(0, Math.Min(255, gray + (bytes[i + channel] - gray) * saturation));
            }
            var result = BitmapSource.Create(pixels.PixelWidth, pixels.PixelHeight, 96, 96, PixelFormats.Bgra32, null, bytes, pixels.PixelWidth * 4);
            result.Freeze();
            return result;
        }

        void UpdateBackgroundPlayback() => idle.SetPlaying(shown != null && shown.Background == "Media" && !blackout);

        void ShowThroughToDesktop()
        {
            if (transparent) return;
            transparent = true;
            var handle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle).CompositionTarget.BackgroundColor = Colors.Transparent;
            var margins = new GlassMargins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(handle, ref margins);
        }

        FontFamily LyricFont => string.IsNullOrWhiteSpace(settings.LyricFont) ? Graphite.Sans : new FontFamily(settings.LyricFont + ", " + Graphite.Sans.Source);

        double LyricScale
        {
            get
            {
                var size = shown != null && shown.LyricSize != "Inherit" ? shown.LyricSize : settings.LyricSize;
                return (size == "S" ? 0.8 : size == "L" ? 1.2 : size == "XL" ? 1.4 : 1) * (PlacementOf(SceneWidgets.Lyrics)?.Scale ?? 1);
            }
        }

        void PollPlayback()
        {
            try
            {
                var snapshot = watcher.Poll();
                playing = snapshot.IsPlaying && snapshot.Track != null;
                if (playing) lastPlayingAt = DateTime.UtcNow;
                if (snapshot.Track == null && track != null) track = null;
            }
            catch (Exception error)
            {
                Log.Write("poll: " + error.Message);
            }
            if (!animating && IsVisible && NeedsFrames)
            {
                animating = true;
                steady.Start();
            }
        }

        bool Active => track != null && (playing || (DateTime.UtcNow - lastPlayingAt).TotalSeconds < settings.IdleAfterPauseSeconds);

        bool NeedsFrames => Active || shown == null || show < 0.999 || PickScene().Id != shown.Id || coverFading.Count > 0 || spectrum != null
                            || Math.Abs(stage.Opacity - (blackout ? 0 : 1)) > 0.001 || Math.Abs(baseFill.Opacity - BaseTarget) > 0.001;

        double BaseTarget => wallpaperFile != "" && !blackout ? 0 : 1;

        public void SetSpotifyLyrics(SpotifyLyrics lyrics)
        {
            spotifyLyrics = lyrics;
            if (track != null && lyrics.Matches(track) && LyricsProvider.Remember(track, lyrics.Lrc)) LoadLyrics(track);
        }

        void OnTrackChanged(TrackInfo next)
        {
            var sameSong = track != null && track.Key == next.Key;
            track = next;
            titleText.Text = next.Title;
            artistText.Text = next.Artist;
            sourceText.Text = next.Source;
            albumValue.Text = string.IsNullOrWhiteSpace(next.Album) ? "—" : next.Album;
            trackValue.Text = next.TrackNumber > 0 ? (next.TrackCount > 0 ? next.TrackNumber + " of " + next.TrackCount : next.TrackNumber.ToString()) : "—";
            videoSource.Text = "NOW WATCHING  ·  " + next.Source.ToUpperInvariant();
            videoTitle.Text = next.Title;
            videoChannel.Text = next.Artist;
            videoChannel.Visibility = string.IsNullOrWhiteSpace(next.Artist) ? Visibility.Collapsed : Visibility.Visible;
            if (next.Artwork != null)
            {
                artImage.Source = videoThumb.Source = Decode(next.Artwork, 1208);
                var tiny = Decode(next.Artwork, 12);
                coverTiny = tiny;
                paintedSaturation = shown == null ? 1 : shown.Saturation;
                SwapCover(Saturate(tiny, paintedSaturation));
                coverAccent = Accent(tiny);
                highlight = Highlight;
            }
            else if (!sameSong) videoThumb.Source = null;
            if (sameSong) return;
            if (spotifyLyrics != null && spotifyLyrics.Matches(next)) LyricsProvider.Remember(next, spotifyLyrics.Lrc);
            LoadLyrics(next);
        }

        async void LoadLyrics(TrackInfo next)
        {
            var request = ++lyricsRequest;
            ShowLyrics(LyricsView.Loading, LyricsKind.None, null);
            LyricsResult result;
            try
            {
                result = await LyricsProvider.FetchAsync(next);
            }
            catch (Exception error)
            {
                Log.Write("lyrics: " + error.Message);
                result = new LyricsResult();
            }
            if (request != lyricsRequest) return;
            if (result.Kind == LyricsKind.Instrumental) ShowLyrics(LyricsView.Instrumental, result.Kind, null);
            else if (result.Lines.Count == 0) ShowLyrics(LyricsView.NotFound, result.Kind, null);
            else ShowLyrics(LyricsView.Lines, result.Kind, result.Lines);
        }

        void ShowLyrics(LyricsView next, LyricsKind kind, List<LyricLine> source)
        {
            view = next;
            lyricsKind = kind;
            lyricsFade = 0;
            BuildLines(source ?? new List<LyricLine>());
            emptyState.Visibility = next == LyricsView.Lines ? Visibility.Collapsed : Visibility.Visible;
            emptyBubble.Pill.Visibility = next == LyricsView.NotFound ? Visibility.Collapsed : Visibility.Visible;
            emptyTitle.Text = next == LyricsView.Instrumental ? "Instrumental" : next == LyricsView.NotFound ? "No lyrics for this song" : "Finding lyrics";
            emptyDetail.Text = next == LyricsView.NotFound ? "LRCLIB has no lyrics for “" + track?.Title + "”" : next == LyricsView.Instrumental ? "Nothing to sing along to. Enjoy the music." : "Searching LRCLIB…";

            LyricsStatus.Save(track?.Key ?? "", next == LyricsView.Loading ? "Searching" : next == LyricsView.Instrumental ? "Instrumental"
                : next == LyricsView.NotFound ? "Not found" : kind == LyricsKind.Plain ? "Unsynced" : "Synced");
        }

        static BitmapSource Decode(byte[] bytes, int width)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = width;
            image.StreamSource = new MemoryStream(bytes);
            image.EndInit();
            image.Freeze();
            return image;
        }

        static Color Accent(BitmapSource tiny)
        {
            var pixels = new FormatConvertedBitmap(tiny, PixelFormats.Bgra32, null, 0);
            var bytes = new byte[pixels.PixelWidth * pixels.PixelHeight * 4];
            pixels.CopyPixels(bytes, pixels.PixelWidth * 4, 0);
            var best = Graphite.Ink;
            var bestChroma = -1;
            for (var i = 0; i < bytes.Length; i += 4)
            {
                var chroma = Math.Max(bytes[i], Math.Max(bytes[i + 1], bytes[i + 2])) - Math.Min(bytes[i], Math.Min(bytes[i + 1], bytes[i + 2]));
                if (chroma <= bestChroma) continue;
                bestChroma = chroma;
                best = Color.FromRgb(bytes[i + 2], bytes[i + 1], bytes[i]);
            }
            if (bestChroma < 40) return Graphite.Ink;
            return Lighten(best, 0.45);
        }

        void SwapCover(BitmapSource tiny)
        {
            var blobs = new Canvas { Width = designWidth, Height = designHeight, Effect = new BlurEffect { Radius = 70, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance } };
            var layer = new CoverLayer { Canvas = new Canvas { Width = designWidth, Height = designHeight, Opacity = 0, ClipToBounds = true, CacheMode = new BitmapCache(0.25), Children = { blobs } } };
            var stretch = Math.Max(designWidth / BaseWidth, designHeight / BaseHeight);
            var placements = new[] { new { X = 330.0, Y = 260.0, Size = 1500.0, Speed = 4.0 }, new { X = 1500.0, Y = 200.0, Size = 1700.0, Speed = -3.0 }, new { X = 960.0, Y = 40.0, Size = 1300.0, Speed = 5.5 } };
            foreach (var p in placements)
            {
                var size = p.Size * stretch;
                var rotate = new RotateTransform(p.Speed * 17, size / 2, size / 2);
                var scale = new ScaleTransform(1, 1, size / 2, size / 2);
                var image = new Image { Source = tiny, Width = size, Height = size, Stretch = Stretch.Fill, RenderTransform = new TransformGroup { Children = { scale, rotate } } };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.Linear);
                Canvas.SetLeft(image, p.X * designWidth / BaseWidth - size / 2);
                Canvas.SetTop(image, p.Y * designHeight / BaseHeight - size / 2);
                blobs.Children.Add(image);
                layer.Blobs.Add(Tuple.Create(rotate, scale, p.Speed, p.X));
            }
            coverHost.Children.Add(layer.Canvas);
            if (cover != null) coverFading.Add(cover);
            cover = layer;
        }

        static bool IsRightToLeft(char c) => (c >= 0x0590 && c <= 0x08FF) || (c >= 0xFB1D && c <= 0xFDFF) || (c >= 0xFE70 && c <= 0xFEFF);

        static FlowDirection? Direction(string text)
        {
            foreach (var c in text)
            {
                if (IsRightToLeft(c)) return FlowDirection.RightToLeft;
                if (char.IsLetter(c)) return FlowDirection.LeftToRight;
            }
            return null;
        }

        static List<LyricWord> Retime(List<LyricWord> words, List<LyricWord> original)
        {
            if (words.Count == 0 || original.Count == 0) return words;
            double start = original.First().Start, end = original.Last().End, from = words.First().Start, span = Math.Max(0.01, words.Last().End - from);
            return words.Select(w => new LyricWord { Text = w.Text + " ", Start = start + (w.Start - from) / span * (end - start), End = start + (w.End - from) / span * (end - start) }).ToList();
        }

        string LeadSinger(List<LyricLine> source)
        {
            var singers = source.Where(line => line.Singer != null).Select(line => line.Singer).ToList();
            if (singers.Count == 0) return null;
            var mainArtist = LyricsProvider.Simplify(System.Text.RegularExpressions.Regex.Split(track?.Artist ?? "", @",|&|\s+(?:feat\.?|ft\.?|x|with)\s+", System.Text.RegularExpressions.RegexOptions.IgnoreCase)[0]);
            return singers.Distinct().FirstOrDefault(singer => mainArtist.Length > 0 && (LyricsProvider.Simplify(singer).Contains(mainArtist) || mainArtist.Contains(LyricsProvider.Simplify(singer))))
                   ?? (singers.Contains("v1") ? "v1" : singers.GroupBy(singer => singer).OrderByDescending(group => group.Count()).First().Key);
        }

        WrapPanel WordsPanel(LineView lineView, List<LyricWord> words, double size, HorizontalAlignment alignment)
        {
            var panel = new WrapPanel
            {
                MaxWidth = lyricsWidth - 20,
                HorizontalAlignment = alignment,
                Margin = new Thickness(0, 0, alignment == HorizontalAlignment.Right ? 20 : 0, 0),
                FlowDirection = Direction(string.Concat(words.Select(w => w.Text))) ?? FlowDirection.LeftToRight
            };
            var font = LyricFont;
            var gap = WordGap * size / 50;
            var inactive = Inactive;
            var runDirection = panel.FlowDirection;
            WrapPanel run = null;
            TextBlock runFirst = null;
            var previousSpace = false;
            foreach (var word in words)
            {
                var wordDirection = Direction(word.Text) ?? runDirection;
                if (wordDirection != runDirection)
                {
                    if (runFirst != null) runFirst.Margin = new Thickness(previousSpace ? gap : 0, 0, 0, 0);
                    runFirst = null;
                    runDirection = wordDirection;
                    run = wordDirection == panel.FlowDirection ? null : new WrapPanel { FlowDirection = wordDirection };
                    if (run != null) panel.Children.Add(run);
                }
                var space = char.IsWhiteSpace(word.Text.LastOrDefault());
                var forward = wordDirection == FlowDirection.LeftToRight;
                var litStart = new GradientStop(highlight, 0);
                var lit = new GradientStop(highlight, 0);
                var dim = new GradientStop(inactive, 0);
                var brush = new LinearGradientBrush(new GradientStopCollection { litStart, lit, dim, new GradientStop(inactive, 1) }, new Point(forward ? 0 : 1, 0), new Point(forward ? 1 : 0, 0));
                var lift = new TranslateTransform();
                var block = new TextBlock
                {
                    Text = word.Text.TrimEnd(), FontFamily = font, FontSize = size, FontWeight = FontWeights.Bold, Foreground = brush, RenderTransform = lift,
                    Margin = run == null ? new Thickness(0, 0, space ? gap : 0, 0) : new Thickness(runFirst != null && previousSpace ? gap : 0, 0, 0, 0)
                };
                (run ?? panel).Children.Add(block);
                if (run != null && runFirst == null) runFirst = block;
                previousSpace = space;
                lineView.Words.Add(new WordView { Word = word, Block = block, LitStart = litStart, LitEdge = lit, DimEdge = dim, Lift = lift });
            }
            return panel;
        }

        void BuildLines(List<LyricLine> source)
        {
            sourceLines = source;
            japaneseSong = source.Any(l => l.Words.Any(w => w.Text.Any(Romanizer.IsKana)));
            var rightToLeftSong = source.Count(l => Direction(string.Concat(l.Words.Select(w => w.Text))) == FlowDirection.RightToLeft) * 2 > source.Count(l => !l.IsGap);
            var songAlignment = settings.LyricAlign == "Center" ? HorizontalAlignment.Center : rightToLeftSong ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            var otherSide = songAlignment == HorizontalAlignment.Left ? HorizontalAlignment.Right : songAlignment == HorizontalAlignment.Right ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            var lead = LeadSinger(source);
            var size = 50 * LyricScale;
            lyricsStack.Children.Clear();
            lines = new List<LineView>();
            foreach (var line in source)
            {
                var lineView = new LineView { Line = line, Blur = new BlurEffect { RenderingBias = RenderingBias.Performance }, Scale = new ScaleTransform(0.96, 0.96) };
                var alignment = line.Singer == null || line.Singer == lead ? songAlignment : otherSide;
                if (line.IsGap)
                {
                    lineView.Bubble = new Bubble(15 * LyricScale);
                    lineView.Bubble.Pill.Margin = songAlignment == HorizontalAlignment.Right ? new Thickness(0, 6, 22, 30) : new Thickness(2, 6, 0, 30);
                    lineView.Bubble.Pill.HorizontalAlignment = songAlignment;
                    lineView.Element = lineView.Bubble.Pill;
                }
                else
                {
                    var original = string.Concat(line.Words.Select(w => w.Text)).Trim();
                    var romanized = settings.RomanizeMode == "Off" ? null : Romanizer.Romanize(original, japaneseSong);
                    var words = romanized != null && settings.RomanizeMode == "Only" ? Retime(LyricsProvider.BuildLine(romanized, line.Start, line.End).Words, line.Words) : line.Words;
                    var main = new List<LyricWord>();
                    var backing = new List<LyricWord>();
                    var depth = 0;
                    foreach (var word in words)
                    {
                        var inside = depth > 0 || "(（".IndexOf(word.Text.TrimStart().FirstOrDefault()) >= 0;
                        depth = Math.Max(0, depth + word.Text.Count(c => c == '(' || c == '（') - word.Text.Count(c => c == ')' || c == '）'));
                        var text = new string(word.Text.Where(c => "()（）".IndexOf(c) < 0).ToArray());
                        if (text.Trim().Length > 0) (inside ? backing : main).Add(new LyricWord { Text = text, Start = word.Start, End = word.End });
                    }
                    var onlyBacking = main.Count == 0;
                    var container = new StackPanel { Margin = new Thickness(0, 0, 0, 24 * LyricScale * settings.LyricLineSpacing), Background = Brushes.Transparent, Cursor = Cursors.Hand };
                    var start = line.Start;
                    container.MouseLeftButtonUp += (s, e) => watcher.Seek(start - settings.LyricOffsetSeconds - (track != null && nudges.TryGetValue(track.Key, out var nudge) ? nudge : 0) + 0.05);
                    if (!onlyBacking) container.Children.Add(WordsPanel(lineView, main, size, alignment));
                    if (backing.Count > 0)
                    {
                        var backingPanel = WordsPanel(lineView, backing, size * 0.62, alignment);
                        backingPanel.Opacity = 0.8;
                        backingPanel.Margin = new Thickness(backingPanel.Margin.Left, onlyBacking ? 0 : 4 * LyricScale, backingPanel.Margin.Right, 0);
                        container.Children.Add(backingPanel);
                    }
                    if (romanized != null && settings.RomanizeMode == "Below")
                        container.Children.Add(new TextBlock { Text = romanized, FontFamily = LyricFont, FontSize = 25 * LyricScale, Foreground = Graphite.Brush(Graphite.Ink, 0xB4), TextWrapping = TextWrapping.Wrap, Width = lyricsWidth - 20, TextAlignment = alignment == HorizontalAlignment.Center ? TextAlignment.Center : alignment == HorizontalAlignment.Right ? TextAlignment.Right : TextAlignment.Left, Margin = new Thickness(2, 2, alignment == HorizontalAlignment.Right ? 20 : 0, 0) });
                    lineView.Element = container;
                }
                if (lineView.Bubble != null) lineView.Element.RenderTransform = null;
                lineView.Host = new Border
                {
                    Child = lineView.Element,
                    CacheMode = lineCache,
                    RenderTransformOrigin = new Point(alignment == HorizontalAlignment.Center ? 0.5 : alignment == HorizontalAlignment.Right ? 1 : 0, 0.5),
                    RenderTransform = lineView.Scale
                };
                lyricsStack.Children.Add(lineView.Host);
                lines.Add(lineView);
            }
            layoutDirty = true;
            snapLines = true;
        }

        void MeasureLines()
        {
            lyricsStack.UpdateLayout();
            emptyState.UpdateLayout();
            Canvas.SetTop(emptyState, (lyricsHeight - emptyState.ActualHeight) / 2);
            videoDetails.UpdateLayout();
            Canvas.SetTop(videoDetails, (designHeight - videoDetails.ActualHeight) / 2);
            foreach (var line in lines)
            {
                line.Top = line.Host.TranslatePoint(new Point(0, 0), lyricsStack).Y;
                line.Height = line.Host.ActualHeight;
            }
            layoutDirty = false;
        }

        static double TargetOpacity(int distance) => distance == 0 ? 1 : distance == 1 ? 0.72 : distance == 2 ? 0.5 : distance == 3 ? 0.36 : 0.24;
        static double TargetBlur(int distance) => distance == 0 ? 0 : distance == 1 ? 0.6 : distance == 2 ? 1.8 : distance == 3 ? 3 : 4.5;

        void OnFrame(object sender, EventArgs e)
        {
            var now = clock.Elapsed.TotalSeconds;
            if (now - lastFrame < 0.0135) return;
            var dt = Math.Min(0.1, now - lastFrame);
            lastFrame = now;
            moving = snapLines;
            if (layoutDirty) MeasureLines();
            if (IsVisible && NeedsFrames) Animate(now, dt);
            else
            {
                animating = false;
                steady.Stop();
            }
            if (smooth == (animating && moving)) return;
            smooth = !smooth;
            if (smooth) CompositionTarget.Rendering += OnFrame; else CompositionTarget.Rendering -= OnFrame;
        }

        void Animate(double now, double dt)
        {
            var active = Active;
            var swap = shown == null || PickScene().Id != shown.Id;
            var target = swap ? 0.0 : 1.0;
            if (target != showTo)
            {
                showFrom = show;
                showTo = target;
                showStart = now;
                showDuration = target > 0 ? settings.TransitionSeconds : settings.TransitionSeconds * 7 / 15;
            }
            show = now - showStart >= showDuration ? showTo : showFrom + (showTo - showFrom) * Graphite.Settle((now - showStart) / showDuration);
            moving |= show != showTo;
            if (swap && show <= 0.001)
            {
                shown = PickScene();
                ShowScene();
            }
            sceneLayer.Opacity = show;
            contentScale.ScaleX = contentScale.ScaleY = 0.97 + 0.03 * show;
            var transitioning = show > 0.001 && show < 0.999;
            contentBlur.Radius = 16 * (1 - show);
            content.Effect = transitioning ? contentBlur : null;
            stage.Opacity = Glide(stage.Opacity, blackout ? 0 : 1, dt, 4);
            baseFill.Opacity = Glide(baseFill.Opacity, BaseTarget, dt, 8);

            AnimateCover(now, dt);
            var videoTarget = shown.Uses(SceneWidgets.Lyrics) && track != null && track.IsVideo && (view == LyricsView.Loading || view == LyricsView.NotFound) ? 1.0 : 0.0;
            if (track != null) videoMix = show <= 0.001 ? videoTarget : Glide(videoMix, videoTarget, dt, 5);
            widgetLayer.Opacity = 1 - videoMix;
            videoLayer.Opacity = videoMix;
            widgetLayer.Visibility = videoMix > 0.999 ? Visibility.Hidden : Visibility.Visible;
            videoLayer.Visibility = videoMix < 0.001 ? Visibility.Hidden : Visibility.Visible;

            if (shown.Uses(SceneWidgets.SongLine) && now >= songLineRefreshAt)
            {
                songLineRefreshAt = now + 0.25;
                UpdateSongLine(active);
            }
            AnimateSpectrum(dt);
            if (show <= 0.001) return;

            var position = watcher.Predict();
            AnimateControls(dt);
            UpdateStats(position);
            if (PlacementOf(SceneWidgets.Lyrics) == null) return;

            lyricsFade = Glide(lyricsFade, 1, dt, 5);
            lyricsStack.Opacity = lyricsFade;
            emptyState.Opacity = lyricsFade;
            if (view != LyricsView.Lines) emptyBubble.Animate(view == LyricsView.Instrumental ? (now % 4.5) / 4.5 * 0.9 : 0.3 + 0.2 * Math.Sin(now * 2), now);
            if (lines.Count == 0) return;

            if (paintedHighlight != highlight)
            {
                paintedHighlight = highlight;
                foreach (var word in lines.SelectMany(line => line.Words))
                    word.LitStart.Color = word.LitEdge.Color = highlight;
            }
            var t = LyricTime(position);
            var unsynced = lyricsKind == LyricsKind.Plain;
            var current = -1;
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].Line.Start <= t) current = i; else break;
            }

            for (int i = 0; i < lines.Count; i++)
            {
                var lineView = lines[i];
                var distance = current < 0 ? i + 1 : Math.Abs(i - current);
                var isCurrent = i == current;
                var visible = distance <= settings.LyricVisibleLines;
                lineView.Host.Visibility = visible ? Visibility.Visible : Visibility.Hidden;
                var cache = visible && !isCurrent ? lineCache : null;
                if (lineView.Host.CacheMode != cache) lineView.Host.CacheMode = cache;
                if (!visible) continue;
                var opacity = unsynced ? (distance <= 2 ? 0.82 : 0.45) : TargetOpacity(distance);
                var blur = unsynced ? 0 : TargetBlur(distance);
                lineView.Opacity = snapLines ? opacity : Glide(lineView.Opacity, opacity, dt, 7 * settings.LyricAnimation);
                lineView.BlurRadius = snapLines ? blur : Glide(lineView.BlurRadius, blur, dt, 7 * settings.LyricAnimation, 0.03);
                lineView.Host.Opacity = lineView.Opacity;
                lineView.Blur.Radius = lineView.BlurRadius;
                var effect = lineView.BlurRadius > 0.05 ? lineView.Blur : null;
                if (lineView.Element.Effect != effect) lineView.Element.Effect = effect;
                var emphasis = unsynced || isCurrent ? 1 : 0.96;
                lineView.Scale.ScaleX = lineView.Scale.ScaleY = snapLines ? emphasis : Glide(lineView.Scale.ScaleX, emphasis, dt, 8 * settings.LyricAnimation, 0.0005);
                if (lineView.Bubble != null) lineView.Bubble.Animate(isCurrent ? Clamp((t - lineView.Line.Start) / Math.Max(0.1, lineView.Line.End - lineView.Line.Start)) : 0, isCurrent ? now : 0);
                else if (unsynced) AnimateWords(lineView, t, false, true, true);
                else AnimateWords(lineView, t, isCurrent, i < current, !lineView.Line.WordTimed && settings.Highlight == "Lines");
            }

            var focus = lines[Math.Max(0, current)];
            var scrollTarget = lyricsHeight * 0.46 - (focus.Top + focus.Height / 2);
            scroll.Y = snapLines ? scrollTarget : Glide(scroll.Y, scrollTarget, dt, 6.5 * settings.LyricAnimation, 0.25);
            snapLines = false;
        }

        void AnimateSpectrum(double dt)
        {
            if (shown.Visualizer == "Off" || !Active || show <= 0.001 || blackout)
            {
                if (spectrum == null) return;
                spectrum.Stop();
                spectrum = null;
                visualizer.Clear();
                visualizer.Visibility = Visibility.Hidden;
                return;
            }
            if (spectrum == null)
            {
                spectrum = new AudioSpectrum(Visualizer.Bands);
                visualizer.Visibility = Visibility.Visible;
            }
            spectrumElapsed += dt;
            if (spectrumElapsed < 0.029) return;
            visualizer.Draw(spectrum.Levels(spectrumElapsed), shown.Visualizer, VisualizerTint, designWidth, designHeight, spectrumElapsed);
            spectrumElapsed = 0;
        }

        void UpdateStats(double position)
        {
            if (track == null) return;
            var duration = Math.Max(track.DurationSeconds, 0);
            var elapsed = (int)Math.Max(0, Math.Min(position, duration > 0 ? duration : position));
            if (elapsed != lastElapsedSecond)
            {
                lastElapsedSecond = elapsed;
                elapsedText.Text = videoElapsed.Text = Graphite.Clock(elapsed);
                remainingText.Text = videoRemaining.Text = duration > 0 ? "-" + Graphite.Clock(Math.Max(0, duration - elapsed)) : "";
            }
            var fraction = duration > 0 ? Clamp(position / duration) : 0;
            progressFill.Width = Math.Round(detailsInner * fraction);
            videoProgress.Width = Math.Round(videoDetails.Width * fraction);
            if (controlsMix < 0.01) return;
            seekFill.Width = Math.Round(SeekWidth * (scrubbing ?? fraction));
            controlsElapsed.Text = elapsedText.Text;
            controlsRemaining.Text = remainingText.Text;
        }

        void AnimateControls(double dt)
        {
            var wanted = IsMouseOver && track != null && settings.HoverControls;
            if (wanted && (DateTime.UtcNow - volumeReadAt).TotalSeconds > 2 && Mouse.Captured == null)
            {
                volumeReadAt = DateTime.UtcNow;
                var volume = AppVolume.Get(watcher.AppId);
                volumeGroup.Visibility = volume.HasValue ? Visibility.Visible : Visibility.Collapsed;
                volumeFill.Width = VolumeWidth * (volume ?? 0);
            }
            controlsMix = Glide(controlsMix, wanted ? 1 : 0, dt, 9);
            controls.Opacity = controlsMix;
            controls.Visibility = controlsMix < 0.01 ? Visibility.Hidden : Visibility.Visible;
            controls.IsHitTestVisible = controlsMix > 0.5;
            var shape = watcher.IsPlaying ? PauseShape : PlayShape;
            if (playGlyph.Data != shape) playGlyph.Data = shape;
        }

        void AnimateWords(LineView lineView, double t, bool isCurrent, bool isPast, bool wholeLine)
        {
            var lineProgress = isCurrent ? Graphite.Settle(Clamp((t - lineView.Line.Start) / 0.35)) : isPast ? 1 : 0;
            foreach (var w in lineView.Words)
            {
                var progress = wholeLine ? lineProgress : isCurrent ? Clamp((t - w.Word.Start) / Math.Max(0.05, w.Word.End - w.Word.Start)) : isPast ? 1 : 0;
                var edge = wholeLine ? (progress > 0 ? 1.2 : -0.2) : progress * 1.25 - 0.12;
                w.LitEdge.Offset = Clamp(edge);
                w.DimEdge.Offset = Clamp(edge + 0.12);
                w.Block.Opacity = wholeLine && isCurrent ? 0.55 + 0.45 * progress : 1;
                var swell = isCurrent ? (wholeLine ? 0.4 * progress : Math.Sin(Math.PI * progress)) : 0;
                w.Lift.Y = wholeLine ? 0 : -4 * swell;
                if (isCurrent && progress > 0 && (wholeLine || progress < 1))
                {
                    var glow = w.Block.Effect as DropShadowEffect;
                    if (glow == null) w.Block.Effect = glow = new DropShadowEffect { ShadowDepth = 0, Color = Graphite.Ink, BlurRadius = 22, RenderingBias = RenderingBias.Performance };
                    var shine = settings.LyricGlow;
                    if (shine > 0)
                    {
                        glow.Color = highlight;
                        glow.BlurRadius = 22 + 20 * shine;
                    }
                    glow.Opacity = Math.Min(1, (wholeLine ? 0.16 + 0.6 * swell : 0.76 * swell) * (1 + 2 * shine));
                }
                else if (w.Block.Effect != null) w.Block.Effect = null;
            }
        }

        void AnimateCover(double now, double dt)
        {
            if (cover != null)
            {
                cover.Canvas.Opacity = Glide(cover.Canvas.Opacity, 1, dt, 1.6);
                if (show > 0.001 && coverHost.Visibility == Visibility.Visible)
                {
                    foreach (var blob in cover.Blobs)
                    {
                        blob.Item1.Angle = blob.Item3 * now * settings.CoverMotion * 1.6;
                        blob.Item2.ScaleX = blob.Item2.ScaleY = 1 + 0.12 * Math.Sin(now * settings.CoverMotion * 0.21 + blob.Item4);
                    }
                }
            }
            for (int i = coverFading.Count - 1; i >= 0; i--)
            {
                var old = coverFading[i];
                old.Canvas.Opacity = Glide(old.Canvas.Opacity, 0, dt, 1.6);
                if (old.Canvas.Opacity < 0.01)
                {
                    coverHost.Children.Remove(old.Canvas);
                    coverFading.RemoveAt(i);
                }
            }
        }

        double Glide(double value, double target, double dt, double rate, double tolerance = 0.002)
        {
            var next = value + (target - value) * (1 - Math.Exp(-dt * rate));
            if (Math.Abs(target - next) < tolerance) return target;
            moving = true;
            return next;
        }

        static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
