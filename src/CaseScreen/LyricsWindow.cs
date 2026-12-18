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
    sealed class Spring
    {
        readonly double frequency, damping;
        double velocity;
        public double Value, Goal;

        public Spring(double value, double frequency, double damping)
        {
            Value = Goal = value;
            this.frequency = frequency * 2 * Math.PI;
            this.damping = damping;
        }

        public bool Resting => Math.Abs(Value - Goal) < 0.0005 && Math.Abs(velocity) < 0.005;

        public void Snap()
        {
            Value = Goal;
            velocity = 0;
        }

        public void Step(double dt)
        {
            var root = Math.Sqrt(1 - damping * damping);
            var decay = Math.Exp(-damping * frequency * dt);
            double cos = Math.Cos(dt * frequency * root), sin = Math.Sin(dt * frequency * root) / root;
            var offset = Value - Goal;
            Value = (offset * (cos + sin * damping) + velocity * sin / frequency) * decay + Goal;
            velocity = (velocity * (cos - sin * damping) - offset * sin * frequency) * decay;
        }
    }

    sealed class WordMotion
    {
        public static readonly WordMotion Word = new WordMotion { Peak = 1.04, Rise = 1.0 / 60, ScaleDamping = 0.64, RiseDamping = 0.52, GlowReach = 5, GlowSpread = 2.5, GlowStrength = 0.35 };
        public static readonly WordMotion Letter = new WordMotion { Peak = 1.175, Rise = 1.0 / 56, ScaleDamping = 0.8, RiseDamping = 0.75, GlowReach = 5, GlowSpread = 10, GlowStrength = 0.8 };

        public const double Rest = 0.95, Sink = 0.01;
        public double Peak, Rise, ScaleDamping, RiseDamping, GlowReach, GlowSpread, GlowStrength;

        static double Between(double progress, double from, double to, double start, double end) => start + (end - start) * (progress - from) / (to - from);

        public double ScaleAt(double progress) => progress < 0.7 ? Between(progress, 0, 0.7, Rest, Peak) : Between(progress, 0.7, 1, Peak, 1);

        public double RiseAt(double progress) => progress < 0.9 ? Between(progress, 0, 0.9, Sink, -Rise) : Between(progress, 0.9, 1, -Rise, 0);

        public static double GlowAt(double progress) => progress < 0.15 ? progress / 0.15 : progress < 0.6 ? 1 : Between(progress, 0.6, 1, 1, 0);
    }

    sealed class WordView
    {
        public LyricWord Word;
        public TextBlock Block;
        public GradientStop LitStart;
        public GradientStop LitEdge;
        public GradientStop DimEdge;
        public TranslateTransform Lift;
        public ScaleTransform Zoom;
        public WordMotion Motion;
        public Spring Scale, Rise, Glow;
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
        public ScaleTransform Fold;
        public double Opacity;
        public double BlurRadius;
        public double Top;
        public double Height;
    }

    sealed class Bubble
    {
        public StackPanel Pill;
        public ScaleTransform Scale;
        public List<Ellipse> Dots = new List<Ellipse>();
        readonly List<TranslateTransform> lifts = new List<TranslateTransform>();
        readonly List<ScaleTransform> zooms = new List<ScaleTransform>();
        readonly DropShadowEffect glow;
        readonly double dotSize;

        public Bubble(double dotSize)
        {
            this.dotSize = dotSize;
            Scale = new ScaleTransform(1, 1);
            glow = new DropShadowEffect { Color = Graphite.Ink, BlurRadius = dotSize * 0.9, ShadowDepth = 0, Opacity = 0, RenderingBias = RenderingBias.Performance };
            Pill = new StackPanel { Orientation = Orientation.Horizontal, Effect = glow, HorizontalAlignment = HorizontalAlignment.Left, RenderTransformOrigin = new Point(0, 0.5), RenderTransform = Scale };
            for (int i = 0; i < 3; i++)
            {
                var zoom = new ScaleTransform(0.75, 0.75);
                var lift = new TranslateTransform();
                var dot = new Ellipse
                {
                    Width = dotSize, Height = dotSize, Fill = Graphite.Brush(Graphite.Ink), Opacity = 0.35, Margin = new Thickness(i == 0 ? 0 : dotSize * 0.45, 0, 0, 0),
                    RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new TransformGroup { Children = { zoom, lift } }
                };
                Pill.Children.Add(dot);
                Dots.Add(dot);
                zooms.Add(zoom);
                lifts.Add(lift);
            }
        }

        public void Animate(double progress, double now)
        {
            var pop = progress > 0.94 ? (progress - 0.94) / 0.06 : 0;
            Scale.ScaleX = Scale.ScaleY = (1 + 0.03 * Math.Sin(now * 2.2)) * (1 + 0.15 * Math.Sin(Math.PI * pop)) * (1 - Graphite.Settle(Math.Max(0, pop * 2 - 1)));
            var lit = 0.0;
            for (int i = 0; i < Dots.Count; i++)
            {
                var sung = Math.Max(0, Math.Min(1, progress * 3 - i));
                lit += sung / Dots.Count;
                Dots[i].Opacity = 0.35 + 0.65 * Math.Min(1, sung / 0.6);
                zooms[i].ScaleX = zooms[i].ScaleY = sung < 0.7 ? 0.75 + 0.3 * Graphite.Settle(sung / 0.7) : 1.05 - 0.05 * (sung - 0.7) / 0.3;
                lifts[i].Y = -0.36 * dotSize * (sung < 0.9 ? Graphite.Settle(sung / 0.9) : 1 - (sung - 0.9) / 0.1);
            }
            glow.Opacity = 0.6 * lit;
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

    sealed class Ember
    {
        public Ellipse Dot;
        public double X, Speed, Offset, Phase;
    }

    enum LyricsView { Loading, Lines, None }

    sealed class LyricsWindow : Window
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct GlassMargins { public int Left, Right, Top, Bottom; }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref GlassMargins margins);

        const double BaseWidth = 1920, BaseHeight = 464;
        const double WordGap = 14;
        const double StatsWidth = 384;
        static readonly Color Dim = Color.FromArgb(0x8C, Graphite.Ink.R, Graphite.Ink.G, Graphite.Ink.B);
        static readonly SceneOptions DefaultOptions = new SceneOptions();
        static readonly Color Soft = Color.FromArgb(0xB4, Graphite.Ink.R, Graphite.Ink.G, Graphite.Ink.B);
        static readonly MeterLook HudLook = new MeterLook { LabelColor = Soft, LabelSize = 24, ValueSize = 96, ValueWeight = FontWeights.Bold, DetailSize = 22, BarHeight = 10, GraphHeight = 48 };
        static readonly MeterLook PanelLook = new MeterLook { LabelColor = Soft, LabelSize = 24, ValueSize = 44, DetailSize = 18, BarHeight = 8, GraphHeight = 28 };
        const double DetailsInner = StatsWidth - 56;
        const double MediaArtHeight = 320, MediaEdge = 72, LoadingSeconds = 8;
        const double HeldSeconds = 1, HeldTail = 0.25, IdleLineScale = 0.95, BlurPerLine = 0.028, BlurLines = 5.465;

        readonly Settings settings;
        readonly NowPlayingWatcher watcher = new NowPlayingWatcher();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly IdleBackground idle = new IdleBackground();
        readonly Grid coverHost = new Grid();
        readonly System.Windows.Shapes.Rectangle tone = new System.Windows.Shapes.Rectangle { IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        readonly BlurEffect backgroundBlur = new BlurEffect { RenderingBias = RenderingBias.Performance };
        BitmapSource coverTiny;
        double paintedSaturation = 1;
        UIElement[] detailsProgress, mediaProgressParts;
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
        readonly TextBlock titleText = Graphite.Text(28, Graphite.Ink, FontWeights.Bold);
        readonly TextBlock artistText = Graphite.Text(21, Graphite.Muted, FontWeights.Normal);
        readonly Canvas lyricsViewport = new Canvas { ClipToBounds = true };
        readonly Border lyricsHost = new Border();
        readonly StackPanel lyricsStack = new StackPanel();
        readonly TranslateTransform scroll = new TranslateTransform();
        readonly StackPanel emptyState = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        readonly TextBlock emptyTitle = Graphite.Text(40, Graphite.Ink, FontWeights.SemiBold);
        readonly Bubble emptyBubble = new Bubble(16);
        readonly Border statsPanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox detailsHost = new FitBox { Padding = 16 };
        readonly TextBlock sourceText = Graphite.Text(22, Soft, FontWeights.SemiBold);
        readonly TextBlock elapsedText = Graphite.Text(96, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock remainingText = Graphite.Text(30, Graphite.Muted, FontWeights.Normal);
        readonly Border progressFill = new Border { Height = 12, CornerRadius = new CornerRadius(6), HorizontalAlignment = HorizontalAlignment.Left, Background = Graphite.Brush(Graphite.Ink) };
        readonly TextBlock albumValue = Graphite.Text(30, Graphite.Ink, FontWeights.SemiBold);
        readonly TextBlock trackValue = Graphite.Text(26, Graphite.Muted, FontWeights.Normal);
        readonly List<CoverLayer> coverFading = new List<CoverLayer>();
        readonly Canvas widgetLayer = new Canvas();
        readonly Canvas mediaLayer = new Canvas { Opacity = 0 };
        readonly Image mediaArt = new Image { Height = MediaArtHeight, Stretch = Stretch.UniformToFill };
        readonly System.Windows.Shapes.Path mediaGlyph = Glyph(PlayShape, 96);
        readonly Border mediaArtBack = new Border
        {
            Height = MediaArtHeight, CornerRadius = new CornerRadius(22), Background = Graphite.Brush(Graphite.Surface, 0xB8),
            Effect = new DropShadowEffect { BlurRadius = 48, ShadowDepth = 10, Opacity = 0.55, RenderingBias = RenderingBias.Performance }
        };
        readonly Border mediaArtFrame = new Border { Height = MediaArtHeight, CornerRadius = new CornerRadius(22), BorderThickness = new Thickness(1), BorderBrush = Graphite.Brush(Graphite.Ink, 0x22) };
        readonly StackPanel mediaDetails = new StackPanel { Effect = TextShadow() };
        readonly TextBlock mediaSource = Graphite.Text(22, Soft, FontWeights.SemiBold);
        readonly TextBlock mediaTitle = Graphite.Text(64, Graphite.Ink, FontWeights.SemiBold);
        readonly TextBlock mediaArtist = Graphite.Text(34, Graphite.Muted, FontWeights.Normal);
        readonly TextBlock mediaElapsed = Graphite.Text(32, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock mediaRemaining = Graphite.Text(26, Graphite.Muted, FontWeights.Normal);
        readonly Border mediaProgress = new Border { Height = 10, CornerRadius = new CornerRadius(5), HorizontalAlignment = HorizontalAlignment.Left, Background = Graphite.Brush(Graphite.Ink) };
        double mediaMix;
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
        readonly TextBlock controlsElapsed = Graphite.Text(15, Graphite.Ink, FontWeights.Normal);
        readonly TextBlock controlsRemaining = Graphite.Text(15, Graphite.Muted, FontWeights.Normal);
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
        readonly Meter[] pcMeters = Meters.Create(PanelLook);
        readonly Meter[] netTileMeters = Meters.CreateNetwork(HudLook);
        readonly System.Windows.Controls.Primitives.UniformGrid netTiles = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox netTilesHost = new FitBox();
        readonly Border netPanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox netPanelHost = new FitBox { Padding = 16 };
        readonly Meter[] netMeters = Meters.CreateNetwork(PanelLook);
        readonly NetworkMonitor network = new NetworkMonitor();
        readonly DispatcherTimer networkTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        NetworkReading lastNetwork;
        readonly Meter[] fpsTileMeters = Meters.CreateFrames(HudLook);
        readonly System.Windows.Controls.Primitives.UniformGrid fpsTiles = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox fpsTilesHost = new FitBox();
        readonly Border fpsPanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox fpsPanelHost = new FitBox { Padding = 16 };
        readonly Meter[] fpsMeters = Meters.CreateFrames(PanelLook);
        readonly FrameMonitor frames = new FrameMonitor();
        readonly DispatcherTimer framesTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        FrameReading lastFrames = new FrameReading();
        readonly Meter[] driveTileMeters = Meters.CreateDrives(HudLook);
        readonly System.Windows.Controls.Primitives.UniformGrid driveTiles = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox driveTilesHost = new FitBox();
        readonly Border drivePanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly FitBox drivePanelHost = new FitBox { Padding = 16 };
        readonly Meter[] driveMeters = Meters.CreateDrives(PanelLook);
        readonly DriveMonitor drives = new DriveMonitor();
        readonly DispatcherTimer drivesTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        DriveReading lastDrives = new DriveReading();        readonly StackPanel weatherHours = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 0) };
        readonly FitBox clockTileHost = new FitBox();
        readonly TextBlock clockTime = Graphite.Text(150, Graphite.Ink, FontWeights.Light), clockDay = Graphite.Text(34, Graphite.Ink, FontWeights.SemiBold), clockDate = Graphite.Text(26, Graphite.Muted, FontWeights.Normal);
        readonly StackPanel clockBare = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Effect = TextShadow() };
        readonly FitBox clockHost = new FitBox { Padding = 32 };
        readonly TextBlock weatherLabel = Graphite.Text(18, Soft, FontWeights.SemiBold), weatherTemperature = Graphite.Text(120, Graphite.Ink, FontWeights.Light), weatherCondition = Graphite.Text(34, Graphite.Ink, FontWeights.SemiBold), weatherRange = Graphite.Text(26, Graphite.Muted, FontWeights.Normal);
        readonly StackPanel weatherBare = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Effect = TextShadow() };
        readonly FitBox weatherHost = new FitBox { Padding = 32 };
        readonly Border clockCard = new Border(), weatherCard = new Border();
        readonly List<Border> cards = new List<Border>();
        readonly WeatherWatcher weather = new WeatherWatcher();
        readonly Border agentsPanel = new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        readonly StackPanel agentRows = new StackPanel();
        readonly FitBox agentsHost = new FitBox { Padding = 16 };
        readonly AgentMonitor agents = new AgentMonitor(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        readonly DispatcherTimer agentsTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        List<AgentSession> agentSessions = new List<AgentSession>();
        bool readingAgents;
        static readonly Color AgentReady = Color.FromRgb(0x5B, 0xD6, 0x8A);
        readonly Canvas styleLayer = new Canvas { IsHitTestVisible = false };
        readonly DispatcherTimer styleTick = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
        readonly List<Ember> embers = new List<Ember>();
        const double CyberHorizon = 0.56;
        readonly List<System.Windows.Shapes.Line> gridRows = new List<System.Windows.Shapes.Line>();
        string builtStyle = "";
        Size builtFor;
        readonly TextBlock songLineTitle = Graphite.Text(30, Graphite.Ink, FontWeights.SemiBold), songLineLyric = Graphite.Text(30, Graphite.Muted, FontWeights.Normal);
        readonly DockPanel songLine = new DockPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(10, 4, 10, 0) };
        readonly FitBox songLineHost = new FitBox { FitWidth = false };
        readonly DispatcherTimer clockTick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        Scene shown;
        WidgetPlacement[] placements = new WidgetPlacement[0];
        Dictionary<string, FrameworkElement[]> widgetElements;
        double lyricsHeight, loadingSince;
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
            networkTick.Tick += (s, e) =>
            {
                lastNetwork = network.Read();
                Meters.Record(netTileMeters, lastNetwork);
                Meters.Record(netMeters, lastNetwork);
                ShowNetwork();
            };
            weather.Changed += UpdateWeather;
            framesTick.Tick += (s, e) =>
            {
                lastFrames = frames.Read();
                Meters.Record(fpsTileMeters, lastFrames);
                Meters.Record(fpsMeters, lastFrames);
                ShowFrames();
            };
            Dispatcher.ShutdownStarted += (s, e) => frames.Stop();
            drivesTick.Tick += (s, e) => RefreshDrives();            agentsTick.Tick += (s, e) => RefreshAgents();
            styleTick.Tick += (s, e) => StyleFrame();
            IsVisibleChanged += (s, e) => UpdateStyleMotion();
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
            UpdateStyleMotion();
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
            Meters.Record(pcTileMeters, reading);
            Meters.Record(pcMeters, reading);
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

        void ShowNetwork()
        {
            var options = Options;
            var enabled = new[] { options.NetworkDown, options.NetworkUp, options.NetworkPing };
            Meters.Show(netTileMeters, lastNetwork ?? new NetworkReading(), enabled, Ink);
            Meters.Show(netMeters, lastNetwork ?? new NetworkReading(), enabled, Ink);
        }

        void ShowFrames()
        {
            var options = Options;
            var enabled = new[] { true, options.FpsLows, options.FpsLows, options.FpsFrameTime };
            var problem = frames.Status == FrameStatus.NeedsPermission ? "needs permission" : frames.Status == FrameStatus.Failed ? "can't measure" : null;
            Meters.Show(fpsTileMeters, lastFrames, problem, enabled, Ink);
            Meters.Show(fpsMeters, lastFrames, problem, enabled, Ink);
        }

        void RefreshDrives()
        {
            lastDrives = drives.Read();
            Meters.Record(driveTileMeters, lastDrives);
            Meters.Record(driveMeters, lastDrives);
            ShowDrives();
        }

        void ShowDrives()
        {
            Meters.Show(driveTileMeters, lastDrives, Options.DrivesSpeed, Ink);
            Meters.Show(driveMeters, lastDrives, Options.DrivesSpeed, Ink);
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

            LayoutMedia();
            if (shown != null) PlaceWidgets();
        }

        void LayoutMedia()
        {
            var art = mediaArt.Source as BitmapSource;
            var showArt = designWidth >= 1300;
            var width = Math.Round(MediaArtHeight * (art == null ? 1 : Math.Max(2.0 / 3, Math.Min(16.0 / 9, (double)art.PixelWidth / art.PixelHeight))));
            foreach (var element in new FrameworkElement[] { mediaArtBack, mediaArt, mediaArtFrame })
            {
                element.Visibility = showArt ? Visibility.Visible : Visibility.Collapsed;
                element.Width = width;
                Canvas.SetLeft(element, MediaEdge);
                Canvas.SetTop(element, (designHeight - MediaArtHeight) / 2);
            }
            mediaArt.Clip = new RectangleGeometry(new Rect(0, 0, width, MediaArtHeight), 22, 22);
            mediaGlyph.Visibility = art == null ? Visibility.Visible : Visibility.Collapsed;
            var left = showArt ? MediaEdge + width + 64 : MediaEdge;
            Canvas.SetLeft(mediaDetails, left);
            mediaDetails.Width = Math.Min(1100, designWidth - left - 96);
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
            ShowDetails();
            Align(details, statsPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(detailsHost, details, 1);

            var pc = PlacementOf(SceneWidgets.Pc);
            var tiles = pc != null && (options.PcStyle == "Tiles" || (options.PcStyle != "Bars" && options.PcStyle != "Compact" && pc.Width / pc.Height >= 1.8));
            foreach (var meter in pcMeters) meter.Compact = options.PcStyle == "Compact";
            foreach (var meter in pcMeters.Concat(pcTileMeters))
            {
                meter.Details = options.PcDetails;
                meter.History = options.PcHistory;
            }
            ShowHardware();
            PlaceFitted(pcTilesHost, tiles ? pc : null, 1);
            Align(pc, pcPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(pcPanelHost, tiles ? null : pc, 1);

            var net = PlacementOf(SceneWidgets.Network);
            var netInTiles = net != null && net.Width / net.Height >= 1.8;
            foreach (var meter in netMeters.Concat(netTileMeters)) meter.History = options.NetworkHistory;
            ShowNetwork();
            PlaceFitted(netTilesHost, netInTiles ? net : null, 1);
            Align(net, netPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(netPanelHost, netInTiles ? null : net, 1);

            var fps = PlacementOf(SceneWidgets.Fps);
            var fpsInTiles = fps != null && fps.Width / fps.Height >= 1.8;
            foreach (var meter in fpsMeters.Concat(fpsTileMeters)) meter.History = options.FpsHistory;
            ShowFrames();
            PlaceFitted(fpsTilesHost, fpsInTiles ? fps : null, 1);
            Align(fps, fpsPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(fpsPanelHost, fpsInTiles ? null : fps, 1);

            var drive = PlacementOf(SceneWidgets.Drives);
            var drivesInTiles = drive != null && drive.Width / drive.Height >= 1.8;
            ShowDrives();
            PlaceFitted(driveTilesHost, drivesInTiles ? drive : null, 1);
            Align(drive, drivePanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(drivePanelHost, drivesInTiles ? null : drive, 1);
            var clock = PlacementOf(SceneWidgets.Clock);
            var clockInTile = clock != null && clock.Tile;
            PlaceFitted(clockTileHost, clockInTile ? clock : null, 1);
            Align(clock, clockCard, HorizontalAlignment.Center, VerticalAlignment.Center);
            Align(PlacementOf(SceneWidgets.Weather), weatherCard, HorizontalAlignment.Center, VerticalAlignment.Center);
            Align(PlacementOf(SceneWidgets.SongLine), songLine, HorizontalAlignment.Stretch, VerticalAlignment.Bottom);
            PlaceFitted(clockHost, clockInTile ? null : clock, 2);
            PlaceFitted(weatherHost, PlacementOf(SceneWidgets.Weather), 1.6);
            var agentsAt = PlacementOf(SceneWidgets.Agents);
            Align(agentsAt, agentsPanel, HorizontalAlignment.Center, VerticalAlignment.Center);
            PlaceFitted(agentsHost, agentsAt, 1.5);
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
            content.Children.Add(styleLayer);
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
            emptyTitle.Text = "Finding lyrics";
            emptyState.Children.Add(emptyTitle);
            lyricsViewport.Children.Add(emptyState);
            lyricsHost.Child = lyricsViewport;
            widgetLayer.Children.Add(lyricsHost);

            BuildStats();
            BuildMeterPanel(pcMeters, pcPanel, pcPanelHost, pcTileMeters, pcTiles, pcTilesHost);
            BuildMeterPanel(netMeters, netPanel, netPanelHost, netTileMeters, netTiles, netTilesHost);
            BuildMeterPanel(fpsMeters, fpsPanel, fpsPanelHost, fpsTileMeters, fpsTiles, fpsTilesHost);
            BuildMeterPanel(driveMeters, drivePanel, drivePanelHost, driveTileMeters, driveTiles, driveTilesHost);
            BuildAgents();
            foreach (var host in new[] { detailsHost, pcPanelHost, pcTilesHost, netPanelHost, netTilesHost, fpsPanelHost, fpsTilesHost, drivePanelHost, driveTilesHost, clockTileHost, clockHost, weatherHost, agentsHost, songLineHost })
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
                [SceneWidgets.Network] = new FrameworkElement[] { netPanelHost, netTilesHost },
                [SceneWidgets.Weather] = new FrameworkElement[] { weatherHost },
                [SceneWidgets.Agents] = new FrameworkElement[] { agentsHost },
                [SceneWidgets.Fps] = new FrameworkElement[] { fpsPanelHost, fpsTilesHost },
                [SceneWidgets.Drives] = new FrameworkElement[] { drivePanelHost, driveTilesHost }
            };

            content.Children.Add(mediaLayer);
            BuildMedia();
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

        void BuildMedia()
        {
            RenderOptions.SetBitmapScalingMode(mediaArt, BitmapScalingMode.HighQuality);
            mediaGlyph.Opacity = 0.35;
            mediaArtBack.Child = mediaGlyph;
            mediaLayer.Children.Add(mediaArtBack);
            mediaLayer.Children.Add(mediaArt);
            mediaLayer.Children.Add(mediaArtFrame);

            mediaTitle.TextWrapping = TextWrapping.Wrap;
            mediaTitle.LineHeight = 76;
            mediaTitle.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            mediaTitle.MaxHeight = 152;
            mediaTitle.Margin = new Thickness(0, 10, 0, 0);
            mediaArtist.Margin = new Thickness(0, 8, 0, 0);
            mediaElapsed.FontFamily = mediaRemaining.FontFamily = Graphite.Mono;
            mediaRemaining.VerticalAlignment = VerticalAlignment.Bottom;
            mediaRemaining.Margin = new Thickness(0, 0, 0, 4);
            DockPanel.SetDock(mediaElapsed, Dock.Left);
            DockPanel.SetDock(mediaRemaining, Dock.Right);
            var times = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 30, 0, 0), Children = { mediaElapsed, mediaRemaining } };
            var bar = new Grid { Height = mediaProgress.Height, Margin = new Thickness(0, 10, 0, 0) };
            bar.Children.Add(new Border { CornerRadius = mediaProgress.CornerRadius, Background = Graphite.Brush(Graphite.Ink, 0x30) });
            bar.Children.Add(mediaProgress);
            mediaProgressParts = new UIElement[] { times, bar };
            foreach (var part in new UIElement[] { mediaSource, mediaTitle, mediaArtist, times, bar }) mediaDetails.Children.Add(part);
            mediaLayer.Children.Add(mediaDetails);
        }

        void BuildStats()
        {
            elapsedText.FontFamily = remainingText.FontFamily = Graphite.Mono;
            elapsedText.LineHeight = 104;
            elapsedText.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            var bar = new Grid { Height = progressFill.Height, Margin = new Thickness(0, 8, 0, 8) };
            bar.Children.Add(new Border { CornerRadius = progressFill.CornerRadius, Background = Graphite.Brush(Graphite.Ink, 0x30) });
            bar.Children.Add(progressFill);
            remainingText.HorizontalAlignment = HorizontalAlignment.Right;
            var elapsed = new Viewbox { Child = elapsedText, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
            detailsProgress = new UIElement[] { elapsed, bar, remainingText };
            albumValue.TextWrapping = TextWrapping.Wrap;
            albumValue.MaxHeight = 80;
            albumValue.Margin = new Thickness(0, 12, 0, 0);
            trackValue.Margin = new Thickness(0, 6, 0, 0);
            FillPanel(statsPanel, new StackPanel { Effect = TextShadow(), Children = { sourceText, elapsed, bar, remainingText, albumValue, trackValue } }, 24);
            detailsHost.Child = statsPanel;
        }

        void ShowDetails()
        {
            albumValue.Visibility = Options.DetailsAlbum && albumValue.Text != "" ? Visibility.Visible : Visibility.Collapsed;
            trackValue.Visibility = Options.DetailsTrack && trackValue.Text != "" ? Visibility.Visible : Visibility.Collapsed;
        }

        static DropShadowEffect TextShadow() => new DropShadowEffect { Color = Colors.Black, BlurRadius = 14, ShadowDepth = 0, Opacity = 0.8, RenderingBias = RenderingBias.Performance };

        void FillPanel(Border panel, UIElement child, double bottomPadding, double width = StatsWidth)
        {
            panel.Child = child;
            panel.Width = width;
            panel.Padding = new Thickness(28, 24, 28, bottomPadding);
            cards.Add(panel);
        }

        static Brush Gradient(Color from, Color to, bool across)
        {
            var brush = new LinearGradientBrush(from, to, across ? 0 : 90);
            brush.Freeze();
            return brush;
        }

        static readonly Brush DefaultEdge = Graphite.Brush(Graphite.Ink, 0x2A);
        static readonly Brush EmberFill = Gradient(Color.FromArgb(0x30, 0xFF, 0x7A, 0x2F), Color.FromArgb(0x0C, 0xFF, 0x3D, 0x00), false);
        static readonly Brush EmberEdge = Graphite.Brush(Color.FromRgb(0xFF, 0x8A, 0x3D), 0x6A);
        static readonly Brush CyberFill = Gradient(Color.FromArgb(0x70, 0x3A, 0x10, 0x66), Color.FromArgb(0x60, 0x0B, 0x0A, 0x1F), false);
        static readonly Brush CyberEdge = Gradient(Color.FromArgb(0xD0, 0xFF, 0x2B, 0xD6), Color.FromArgb(0xD0, 0x00, 0xE5, 0xFF), true);

        static void PaintCard(Border card, string style)
        {
            var cyber = style == "Cyber";
            card.CornerRadius = new CornerRadius(cyber ? 6 : 22);
            card.BorderThickness = new Thickness(cyber ? 1.5 : 1);
            card.Background = style == "Ember" ? EmberFill : cyber ? CyberFill : Graphite.Glass(0x1C, 0x06);
            card.BorderBrush = style == "Ember" ? EmberEdge : cyber ? CyberEdge : DefaultEdge;
        }

        void ApplyCards()
        {
            foreach (var card in cards) PaintCard(card, shown.Style);
            foreach (var card in new[] { clockCard, weatherCard })
            {
                if (shown.GlassCards) PaintCard(card, shown.Style);
                else
                {
                    card.Background = card.BorderBrush = null;
                    card.BorderThickness = new Thickness(0);
                }
                card.Padding = shown.GlassCards ? new Thickness(48, 24, 48, 30) : new Thickness(0);
            }
        }

        void BuildMeterPanel(Meter[] rowMeters, Border panel, FitBox panelHost, Meter[] tileMeters, System.Windows.Controls.Primitives.UniformGrid tiles, FitBox tilesHost)
        {
            var stack = new StackPanel { Effect = TextShadow() };
            foreach (var meter in rowMeters)
            {
                var row = meter.Row();
                row.Margin = new Thickness(0, 0, 0, 14);
                stack.Children.Add(row);
            }
            FillPanel(panel, stack, 10);
            panelHost.Child = panel;
            foreach (var meter in tileMeters)
            {
                var tile = meter.Tile();
                cards.Add(tile);
                tiles.Children.Add(tile);
            }
            tilesHost.Child = tiles;
        }

        void BuildClock()
        {
            clockTime.TextTrimming = TextTrimming.None;
            clockTime.HorizontalAlignment = clockDay.HorizontalAlignment = clockDate.HorizontalAlignment = HorizontalAlignment.Center;
            clockDay.Margin = new Thickness(0, 0, 0, 2);
            foreach (var text in new[] { clockTime, clockDay, clockDate }) clockBare.Children.Add(text);
            clockCard.Child = clockBare;
            clockHost.Child = clockCard;
            var tile = clockTile.Tile();
            cards.Add(tile);
            clockTileHost.Child = new Grid { VerticalAlignment = VerticalAlignment.Center, Children = { tile } };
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
            weatherBare.Children.Add(weatherHours);
            weatherCard.Child = weatherBare;
            weatherHost.Child = weatherCard;
            UpdateWeather();
        }

        void UpdateWeather()
        {
            var reading = weather.Current;
            weatherCondition.Visibility = Options.WeatherCondition ? Visibility.Visible : Visibility.Collapsed;
            weatherRange.Visibility = Options.WeatherRange ? Visibility.Visible : Visibility.Collapsed;
            weatherHours.Children.Clear();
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
            if (!Options.WeatherHourly) return;
            foreach (var hour in reading.Hours)
            {
                var time = Graphite.Text(22, Graphite.Muted, FontWeights.Normal);
                time.Text = hour.Time.ToString(Options.ClockHour24 ? "HH:mm" : "h tt");
                var degrees = Graphite.Text(30, Ink, FontWeights.SemiBold);
                degrees.Text = Degrees(hour.Temperature);
                foreach (var text in new[] { time, degrees })
                {
                    text.TextTrimming = TextTrimming.None;
                    text.HorizontalAlignment = HorizontalAlignment.Center;
                }
                weatherHours.Children.Add(new StackPanel { Margin = new Thickness(16, 0, 16, 0), Children = { time, degrees } });
            }
        }

        void BuildAgents()
        {
            var label = Graphite.Text(PanelLook.LabelSize, Soft, FontWeights.SemiBold);
            label.Text = "CODING AGENTS";
            FillPanel(agentsPanel, new StackPanel { Effect = TextShadow(), Children = { label, agentRows } }, 26, 560);
            agentsHost.Child = agentsPanel;
        }

        async void RefreshAgents()
        {
            if (readingAgents) return;
            readingAgents = true;
            var options = Options;
            try
            {
                agentSessions = await System.Threading.Tasks.Task.Run(() => agents.Read(options.AgentsClaude, options.AgentsCodex, 3));
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Log.Write("agents: " + error.Message);
            }
            finally
            {
                readingAgents = false;
            }
            ShowAgents();
        }

        static string Ago(TimeSpan? span) =>
            span == null ? null : span.Value.TotalMinutes < 1 ? Math.Max(0, (int)span.Value.TotalSeconds) + " s" : span.Value.TotalHours < 1 ? (int)span.Value.TotalMinutes + " min" : (int)span.Value.TotalHours + " h " + span.Value.Minutes + " min";

        void ShowAgents()
        {
            agentRows.Children.Clear();
            if (agentSessions.Count == 0)
            {
                var none = Graphite.Text(26, Graphite.Muted, FontWeights.Normal);
                none.Text = "No sessions in the last 30 minutes";
                none.Margin = new Thickness(0, 14, 0, 0);
                agentRows.Children.Add(none);
                return;
            }
            var now = DateTime.UtcNow;
            foreach (var session in agentSessions)
            {
                var title = Graphite.Text(30, Ink, FontWeights.SemiBold);
                title.Text = session.Title;
                var state = Graphite.Text(22, Graphite.Muted, FontWeights.Normal);
                state.Text = string.Join("  ·  ", new[] { session.Agent, session.Waiting ? "Your turn" : "Working", Ago(now - session.Since) }.Where(part => part != null));
                var dot = new Ellipse { Width = 14, Height = 14, Fill = Graphite.Brush(session.Waiting ? AgentReady : Graphite.Wip), Margin = new Thickness(0, 13, 16, 0), VerticalAlignment = VerticalAlignment.Top };
                DockPanel.SetDock(dot, Dock.Left);
                agentRows.Children.Add(new DockPanel { Margin = new Thickness(0, 16, 0, 0), Children = { dot, new StackPanel { Children = { title, state } } } });
            }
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
            var line = lyricsKind == LyricsKind.Words || lyricsKind == LyricsKind.Lines ? sourceLines.LastOrDefault(l => l.Start <= t) : null;
            songLineLyric.Text = line == null || line.IsGap ? "" : string.Concat(line.Words.Select(w => w.Text)).Trim();
        }

        Scene FindScene(string id) => settings.Resolve(settings.Scenes.FirstOrDefault(scene => scene.Id == id) ?? settings.Scenes[0]);

        Scene PickScene() => FindScene(settings.SceneOverride != "" ? settings.SceneOverride : ruleScene != "" ? ruleScene : Active ? settings.SceneMusic : settings.SceneIdle);

        void ApplySettings()
        {
            var font = LyricFont;
            foreach (var text in new[] { titleText, artistText, emptyTitle, mediaTitle, mediaArtist }) text.FontFamily = font;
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

            ApplyCards();
            ApplyStyle();
            UpdateClock();
            clockTick.IsEnabled = shown.Uses(SceneWidgets.Clock);
            networkTick.IsEnabled = shown.Uses(SceneWidgets.Network);
            agentsTick.IsEnabled = shown.Uses(SceneWidgets.Agents);
            if (shown.Uses(SceneWidgets.Fps)) frames.Start();
            else frames.Stop();
            framesTick.IsEnabled = shown.Uses(SceneWidgets.Fps);
            drivesTick.IsEnabled = shown.Uses(SceneWidgets.Drives);
            if (drivesTick.IsEnabled) RefreshDrives();
            ShowFrames();            if (agentsTick.IsEnabled) RefreshAgents();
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
            foreach (var text in new[] { titleText, elapsedText, albumValue, mediaTitle, mediaElapsed, clockTime, clockDay, weatherTemperature, weatherCondition, songLineTitle }) text.Foreground = brush;
            foreach (var hour in weatherHours.Children.OfType<StackPanel>()) ((TextBlock)hour.Children[1]).Foreground = brush;
            ShowAgents();
        }

        void ApplyStyle()
        {
            var size = new Size(designWidth, designHeight);
            if (shown.Style != builtStyle || size != builtFor)
            {
                builtStyle = shown.Style;
                builtFor = size;
                styleLayer.Children.Clear();
                embers.Clear();
                gridRows.Clear();
                if (builtStyle == "Ember") BuildEmbers();
                else if (builtStyle == "Cyber") BuildGrid();
            }
            UpdateStyleMotion();
        }

        void UpdateStyleMotion()
        {
            styleTick.IsEnabled = shown != null && shown.Style != "Default" && !blackout && IsVisible;
            if (styleTick.IsEnabled) StyleFrame();
        }

        void BuildEmbers()
        {
            var warm = Color.FromRgb(0xFF, 0x5A, 0x1F);
            styleLayer.Children.Add(new System.Windows.Shapes.Rectangle
            {
                Width = designWidth, Height = designHeight,
                Fill = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, warm.R, warm.G, warm.B), 0.4), new GradientStop(Color.FromArgb(0x50, warm.R, warm.G, warm.B), 1) }, 90)
            });
            var spark = new RadialGradientBrush(Color.FromRgb(0xFF, 0xE2, 0xA8), Color.FromArgb(0, 0xFF, 0x6A, 0x1F));
            spark.Freeze();
            var random = new Random(7);
            for (var i = 0; i < 28; i++)
            {
                var size = 6 + random.NextDouble() * 12;
                var ember = new Ember { Dot = new Ellipse { Width = size, Height = size, Fill = spark }, X = random.NextDouble(), Speed = 0.03 + random.NextDouble() * 0.06, Offset = random.NextDouble(), Phase = random.NextDouble() * 6.3 };
                embers.Add(ember);
                styleLayer.Children.Add(ember.Dot);
            }
        }

        void BuildGrid()
        {
            var horizon = designHeight * CyberHorizon;
            var pink = Color.FromRgb(0xFF, 0x2B, 0xD6);
            var cyan = Color.FromRgb(0x00, 0xE5, 0xFF);
            var band = new System.Windows.Shapes.Rectangle
            {
                Width = designWidth, Height = 90,
                Fill = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, pink.R, pink.G, pink.B), 0), new GradientStop(Color.FromArgb(0x48, pink.R, pink.G, pink.B), 0.7), new GradientStop(Color.FromArgb(0, pink.R, pink.G, pink.B), 1) }, 90)
            };
            Canvas.SetTop(band, horizon - 66);
            styleLayer.Children.Add(band);
            var fade = new LinearGradientBrush(Color.FromArgb(0, cyan.R, cyan.G, cyan.B), Color.FromArgb(0x90, cyan.R, cyan.G, cyan.B), new Point(0, horizon), new Point(0, designHeight)) { MappingMode = BrushMappingMode.Absolute };
            fade.Freeze();
            for (var i = -16; i <= 16; i++)
                styleLayer.Children.Add(new System.Windows.Shapes.Line { X1 = designWidth / 2, Y1 = horizon, X2 = designWidth / 2 + i * 150, Y2 = designHeight, Stroke = fade, StrokeThickness = 1.5 });
            var rowStroke = Graphite.Brush(pink, 0x90);
            for (var i = 0; i < 9; i++)
            {
                var row = new System.Windows.Shapes.Line { X1 = 0, X2 = designWidth, Stroke = rowStroke, StrokeThickness = 1.5 };
                gridRows.Add(row);
                styleLayer.Children.Add(row);
            }
        }

        void StyleFrame()
        {
            var t = clock.Elapsed.TotalSeconds;
            foreach (var ember in embers)
            {
                var rise = (t * ember.Speed + ember.Offset) % 1;
                Canvas.SetLeft(ember.Dot, ember.X * designWidth + Math.Sin(t * 0.8 + ember.Phase) * 24);
                Canvas.SetTop(ember.Dot, designHeight * (1.02 - rise * 0.9));
                ember.Dot.Opacity = Math.Sin(Math.PI * rise) * 0.85;
            }
            var horizon = designHeight * CyberHorizon;
            for (var i = 0; i < gridRows.Count; i++)
            {
                var depth = (i + t * 0.35 % 1) / gridRows.Count;
                gridRows[i].Y1 = gridRows[i].Y2 = horizon + (designHeight - horizon) * depth * depth;
                gridRows[i].Opacity = Math.Min(1, depth * 1.6);
            }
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
            if (lyrics.Json == spotifyLyrics?.Json) return;
            spotifyLyrics = lyrics;
            if (track != null && lyrics.Matches(track)) LoadLyrics();
        }

        void OnTrackChanged(TrackInfo next)
        {
            var sameSong = track != null && track.Key == next.Key;
            track = next;
            titleText.Text = next.Title;
            artistText.Text = next.Artist;
            sourceText.Text = next.Source.ToUpperInvariant();
            albumValue.Text = next.Album.Trim();
            trackValue.Text = next.TrackNumber > 0 ? "Track " + next.TrackNumber + (next.TrackCount > 0 ? " of " + next.TrackCount : "") : "";
            ShowDetails();
            mediaSource.Text = (next.IsVideo ? "NOW WATCHING" : "NOW PLAYING") + "  ·  " + next.Source.ToUpperInvariant();
            mediaTitle.Text = next.Title;
            mediaArtist.Text = next.Artist;
            mediaArtist.Visibility = string.IsNullOrWhiteSpace(next.Artist) ? Visibility.Collapsed : Visibility.Visible;
            if (next.Artwork != null)
            {
                artImage.Source = mediaArt.Source = Decode(next.Artwork, 1208);
                var tiny = Decode(next.Artwork, 12);
                coverTiny = tiny;
                paintedSaturation = shown == null ? 1 : shown.Saturation;
                SwapCover(Saturate(tiny, paintedSaturation));
                coverAccent = Accent(tiny);
                highlight = Highlight;
            }
            else if (!sameSong) mediaArt.Source = null;
            LayoutMedia();
            if (!sameSong) LoadLyrics();
        }

        void LoadLyrics()
        {
            if (track.Source != "Spotify") ShowLyrics(LyricsView.None, new LyricsResult());
            else if (spotifyLyrics == null || !spotifyLyrics.Matches(track)) ShowLyrics(LyricsView.Loading, new LyricsResult());
            else
            {
                var result = new LyricsResult();
                try
                {
                    if (spotifyLyrics.Lyrics != null) result = LyricsParser.Parse(spotifyLyrics.Lyrics, track.DurationSeconds);
                }
                catch (Exception error)
                {
                    Log.Write("lyrics: " + error.Message);
                }
                ShowLyrics(result.Kind == LyricsKind.None ? LyricsView.None : LyricsView.Lines, result);
            }
        }

        void ShowLyrics(LyricsView next, LyricsResult result)
        {
            view = next;
            lyricsKind = result.Kind;
            lyricsFade = 0;
            loadingSince = clock.Elapsed.TotalSeconds;
            BuildLines(result.Lines);
            emptyState.Visibility = next == LyricsView.Loading ? Visibility.Visible : Visibility.Collapsed;
            LyricsStatus.Save(track.Key, next == LyricsView.Loading ? "Searching" : next == LyricsView.Lines ? result.Kind.ToString() : track.Source == "Spotify" ? "Not found" : "",
                next == LyricsView.Lines ? spotifyLyrics.Source : "");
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
                var held = lineView.Line.WordTimed && forward && word.End - word.Start >= HeldSeconds;
                var pieces = held ? Letters(word) : new List<LyricWord> { word };
                var motion = pieces.Count > 1 ? WordMotion.Letter : WordMotion.Word;
                foreach (var piece in pieces)
                {
                    var litStart = new GradientStop(highlight, 0);
                    var lit = new GradientStop(highlight, 0);
                    var dim = new GradientStop(inactive, 0);
                    var brush = new LinearGradientBrush(new GradientStopCollection { litStart, lit, dim, new GradientStop(inactive, 1) }, new Point(forward ? 0 : 1, 0), new Point(forward ? 1 : 0, 0));
                    var lift = new TranslateTransform(0, WordMotion.Sink * size);
                    var zoom = new ScaleTransform(WordMotion.Rest, WordMotion.Rest);
                    var last = piece == pieces[pieces.Count - 1];
                    var block = new TextBlock
                    {
                        Text = piece.Text.TrimEnd(), FontFamily = font, FontSize = size, FontWeight = FontWeights.Bold, Foreground = brush,
                        RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new TransformGroup { Children = { zoom, lift } },
                        Margin = run == null ? new Thickness(0, 0, space && last ? gap : 0, 0) : new Thickness(runFirst != null && previousSpace ? gap : 0, 0, 0, 0)
                    };
                    (run ?? panel).Children.Add(block);
                    if (run != null && runFirst == null) runFirst = block;
                    lineView.Words.Add(new WordView
                    {
                        Word = piece, Block = block, LitStart = litStart, LitEdge = lit, DimEdge = dim, Lift = lift, Zoom = zoom, Motion = motion,
                        Scale = new Spring(WordMotion.Rest, 0.88, motion.ScaleDamping), Rise = new Spring(WordMotion.Sink, 1.45, motion.RiseDamping), Glow = new Spring(0, 1.18, 0.56)
                    });
                }
                previousSpace = space;
            }
            return panel;
        }

        static List<LyricWord> Letters(LyricWord word)
        {
            var letters = new List<string>();
            var elements = System.Globalization.StringInfo.GetTextElementEnumerator(word.Text.TrimEnd());
            while (elements.MoveNext()) letters.Add((string)elements.Current);
            if (letters.Count < 2) return new List<LyricWord> { word };
            var each = (word.End - HeldTail - word.Start) / letters.Count;
            return letters.Select((letter, index) => new LyricWord { Text = letter, Start = word.Start + index * each, End = word.Start + (index + 1) * each }).ToList();
        }

        void BuildLines(List<LyricLine> source)
        {
            sourceLines = source;
            japaneseSong = source.Any(l => l.Words.Any(w => w.Text.Any(Romanizer.IsKana)));
            var rightToLeftSong = source.Count(l => Direction(string.Concat(l.Words.Select(w => w.Text))) == FlowDirection.RightToLeft) * 2 > source.Count(l => !l.IsGap);
            var songAlignment = settings.LyricAlign == "Center" ? HorizontalAlignment.Center : rightToLeftSong ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            var otherSide = songAlignment == HorizontalAlignment.Left ? HorizontalAlignment.Right : songAlignment == HorizontalAlignment.Right ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            var size = 50 * LyricScale;
            lyricsStack.Children.Clear();
            lines = new List<LineView>();
            foreach (var line in source)
            {
                var lineView = new LineView { Line = line, Blur = new BlurEffect { RenderingBias = RenderingBias.Performance }, Scale = new ScaleTransform(IdleLineScale, IdleLineScale) };
                var alignment = line.Opposite ? otherSide : songAlignment;
                if (line.IsGap)
                {
                    lineView.Bubble = new Bubble(20 * LyricScale);
                    lineView.Bubble.Pill.Margin = songAlignment == HorizontalAlignment.Right ? new Thickness(0, 22 * LyricScale, 30, 40 * LyricScale) : new Thickness(10, 22 * LyricScale, 0, 40 * LyricScale);
                    lineView.Bubble.Pill.HorizontalAlignment = songAlignment;
                    lineView.Bubble.Pill.RenderTransformOrigin = new Point(songAlignment == HorizontalAlignment.Right ? 1 : songAlignment == HorizontalAlignment.Center ? 0.5 : 0, 0.5);
                    lineView.Element = lineView.Bubble.Pill;
                    lineView.Fold = new ScaleTransform(1, 0);
                }
                else
                {
                    var original = string.Concat(line.Words.Select(w => w.Text)).Trim();
                    var romanized = settings.RomanizeMode == "Off" ? null : Romanizer.Romanize(original, japaneseSong);
                    var words = romanized != null && settings.RomanizeMode == "Only" ? Retime(LyricsParser.Spread(romanized, line.Start, line.End).Words, line.Words) : line.Words;
                    var main = new List<LyricWord>();
                    var backing = line.Backing.Select(word => new LyricWord { Text = new string(word.Text.Where(c => "()（）".IndexOf(c) < 0).ToArray()), Start = word.Start, End = word.End }).Where(word => word.Text.Trim().Length > 0).ToList();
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
                lineView.Host = new Border
                {
                    Child = lineView.Element,
                    LayoutTransform = lineView.Fold,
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
            mediaDetails.UpdateLayout();
            Canvas.SetTop(mediaDetails, (designHeight - mediaDetails.ActualHeight) / 2);
            foreach (var line in lines)
            {
                line.Top = line.Host.TranslatePoint(new Point(0, 0), lyricsStack).Y;
                line.Height = line.Host.ActualHeight;
            }
            layoutDirty = false;
        }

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
            if (track != null && view == LyricsView.Loading && now - loadingSince > LoadingSeconds) ShowLyrics(LyricsView.None, new LyricsResult());
            var mediaTarget = shown.Uses(SceneWidgets.Lyrics) && track != null && view == LyricsView.None ? 1.0 : 0.0;
            if (track != null) mediaMix = show <= 0.001 ? mediaTarget : Glide(mediaMix, mediaTarget, dt, 5);
            widgetLayer.Opacity = 1 - mediaMix;
            mediaLayer.Opacity = mediaMix;
            widgetLayer.Visibility = mediaMix > 0.999 ? Visibility.Hidden : Visibility.Visible;
            mediaLayer.Visibility = mediaMix < 0.001 ? Visibility.Hidden : Visibility.Visible;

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
            if (view == LyricsView.Loading) emptyBubble.Animate(0.3 + 0.2 * Math.Sin(now * 2), now);
            if (lines.Count == 0) return;

            if (paintedHighlight != highlight)
            {
                paintedHighlight = highlight;
                foreach (var word in lines.SelectMany(line => line.Words))
                    word.LitStart.Color = word.LitEdge.Color = highlight;
            }
            var t = LyricTime(position);
            var unsynced = lyricsKind == LyricsKind.Unsynced;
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
                if (lineView.Fold != null)
                {
                    var open = snapLines || !visible ? (isCurrent ? 1 : 0) : Glide(lineView.Fold.ScaleY, isCurrent ? 1 : 0, dt, 9 * settings.LyricAnimation, 0.004);
                    if (open != lineView.Fold.ScaleY)
                    {
                        lineView.Fold.ScaleY = open;
                        layoutDirty = true;
                    }
                }
                var cache = visible && !isCurrent && (snapLines || lineView.Words.All(word => word.Scale.Resting && word.Rise.Resting && word.Glow.Resting)) ? lineCache : null;
                if (lineView.Host.CacheMode != cache) lineView.Host.CacheMode = cache;
                if (!visible) continue;
                var resting = lineView.Bubble != null && !isCurrent;
                var opacity = unsynced ? (distance <= 2 ? 0.82 : 0.45) : isCurrent ? 1 : resting ? 0 : i < current ? 0.5 : 0.9;
                var blur = unsynced ? 0 : BlurPerLine * 50 * LyricScale * Math.Min(distance, BlurLines);
                lineView.Opacity = snapLines || resting ? opacity : Glide(lineView.Opacity, opacity, dt, 7 * settings.LyricAnimation);
                lineView.BlurRadius = snapLines ? blur : Glide(lineView.BlurRadius, blur, dt, 7 * settings.LyricAnimation, 0.03);
                lineView.Host.Opacity = lineView.Opacity;
                lineView.Blur.Radius = lineView.BlurRadius;
                var effect = lineView.BlurRadius > 0.05 ? lineView.Blur : null;
                if (lineView.Element.Effect != effect) lineView.Element.Effect = effect;
                var emphasis = unsynced || isCurrent ? 1 : IdleLineScale;
                lineView.Scale.ScaleX = lineView.Scale.ScaleY = snapLines ? emphasis : Glide(lineView.Scale.ScaleX, emphasis, dt, 8 * settings.LyricAnimation, 0.0005);
                if (lineView.Bubble != null) lineView.Bubble.Animate(isCurrent ? Clamp((t - lineView.Line.Start) / Math.Max(0.1, lineView.Line.End - lineView.Line.Start)) : 0, isCurrent ? now : 0);
                else if (unsynced) AnimateWords(lineView, t, false, true, true, dt);
                else AnimateWords(lineView, t, isCurrent, i < current, !lineView.Line.WordTimed && settings.Highlight == "Lines", dt);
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
                elapsedText.Text = mediaElapsed.Text = Graphite.Clock(elapsed);
                remainingText.Text = mediaRemaining.Text = duration > 0 ? "-" + Graphite.Clock(Math.Max(0, duration - elapsed)) : "";
            }
            var timed = duration > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (mediaProgressParts[0].Visibility != timed)
            {
                foreach (var part in mediaProgressParts) part.Visibility = timed;
                layoutDirty = true;
            }
            var fraction = duration > 0 ? Clamp(position / duration) : 0;
            progressFill.Width = Math.Round(DetailsInner * fraction);
            mediaProgress.Width = Math.Round(mediaDetails.Width * fraction);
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

        void AnimateWords(LineView lineView, double t, bool isCurrent, bool isPast, bool wholeLine, double dt)
        {
            var lineProgress = isCurrent ? Graphite.Settle(Clamp((t - lineView.Line.Start) / 0.35)) : isPast ? 1 : 0;
            var timed = lineView.Line.WordTimed && !wholeLine;
            var shine = settings.LyricGlow;
            foreach (var w in lineView.Words)
            {
                var progress = wholeLine ? lineProgress : isCurrent ? Clamp((t - w.Word.Start) / Math.Max(0.05, w.Word.End - w.Word.Start)) : isPast ? 1 : 0;
                var edge = wholeLine ? (progress > 0 ? 1.2 : -0.2) : progress * 1.2 - 0.2;
                w.LitEdge.Offset = Clamp(edge);
                w.DimEdge.Offset = Clamp(edge + 0.2);
                w.Block.Opacity = wholeLine && isCurrent ? 0.55 + 0.45 * progress : 1;
                var singing = isCurrent && progress > 0 && progress < 1;
                w.Scale.Goal = !timed ? 1 : singing ? w.Motion.ScaleAt(progress) : progress >= 1 ? 1 : WordMotion.Rest;
                w.Rise.Goal = !timed ? 0 : singing ? w.Motion.RiseAt(progress) : progress >= 1 ? 0 : WordMotion.Sink;
                w.Glow.Goal = !isCurrent ? 0 : wholeLine ? 0.4 * progress : singing ? (timed ? 1 : 0.4) * WordMotion.GlowAt(progress) : 0;
                Drive(w.Scale, dt);
                Drive(w.Rise, dt);
                Drive(w.Glow, dt);
                w.Zoom.ScaleX = w.Zoom.ScaleY = w.Scale.Value;
                w.Lift.Y = w.Rise.Value * w.Block.FontSize;
                var lit = Math.Max(0, w.Glow.Value);
                if (lit > 0.01)
                {
                    var glow = w.Block.Effect as DropShadowEffect;
                    if (glow == null) w.Block.Effect = glow = new DropShadowEffect { ShadowDepth = 0, RenderingBias = RenderingBias.Performance };
                    glow.Color = shine > 0 ? highlight : Graphite.Ink;
                    glow.BlurRadius = (w.Motion.GlowReach + w.Motion.GlowSpread * lit) * w.Block.FontSize / 56 * (1 + shine);
                    glow.Opacity = Math.Min(1, w.Motion.GlowStrength * lit * (1 + 2 * shine));
                }
                else if (w.Block.Effect != null) w.Block.Effect = null;
            }
        }

        void Drive(Spring spring, double dt)
        {
            if (snapLines || spring.Resting) spring.Snap();
            else
            {
                spring.Step(dt);
                moving = true;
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
