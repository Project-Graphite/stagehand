using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Stagehand
{
    sealed class IdleBackground : Canvas
    {
        public const double MaxZoom = 4;
        static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp" };
        MediaElement video;
        bool wantPlaying;

        public IdleBackground()
        {
            ClipToBounds = true;
            Background = Graphite.Brush(Graphite.Paper);
            SizeChanged += (s, e) => Fit();
        }

        public double Zoom { get; private set; } = 1;
        public double FocusX { get; private set; } = 0.5;
        public double FocusY { get; private set; } = 0.5;

        FrameworkElement Media => Children.Count > 0 ? (FrameworkElement)Children[0] : null;

        public void Load(string path)
        {
            Children.Clear();
            video = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Background = new RadialGradientBrush(Color.FromRgb(0x1C, 0x1C, 0x21), Graphite.Paper) { Center = new Point(0.72, 0.35), GradientOrigin = new Point(0.72, 0.35), RadiusX = 0.6, RadiusY = 1.6 };
                return;
            }
            Background = Graphite.Brush(Graphite.Paper);

            if (ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path);
                image.EndInit();
                image.Freeze();
                var element = new Image { Source = image, Stretch = Stretch.Fill };
                RenderOptions.SetBitmapScalingMode(element, BitmapScalingMode.HighQuality);
                Children.Add(element);
                Fit();
                return;
            }

            video = new MediaElement { Source = new Uri(path), LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual, IsMuted = true, Stretch = Stretch.Fill };
            video.MediaOpened += (s, e) => Fit();
            video.MediaEnded += (s, e) =>
            {
                var ended = (MediaElement)s;
                ended.Position = TimeSpan.Zero;
                ended.Play();
            };
            Children.Add(video);
            video.Play();
            if (!wantPlaying) video.Pause();
        }

        public void SetPlaying(bool play)
        {
            if (play == wantPlaying) return;
            wantPlaying = play;
            if (video == null) return;
            if (play) video.Play(); else video.Pause();
        }

        public void Frame(double zoom, double focusX, double focusY)
        {
            Zoom = Math.Max(1, Math.Min(MaxZoom, zoom));
            FocusX = Math.Max(0, Math.Min(1, focusX));
            FocusY = Math.Max(0, Math.Min(1, focusY));
            Fit();
        }

        void Fit()
        {
            var media = Media;
            if (media == null || ActualWidth <= 0) return;
            double sourceWidth, sourceHeight;
            if (media is Image image && image.Source is BitmapSource bitmap) { sourceWidth = bitmap.PixelWidth; sourceHeight = bitmap.PixelHeight; }
            else if (media is MediaElement player && player.NaturalVideoWidth > 0) { sourceWidth = player.NaturalVideoWidth; sourceHeight = player.NaturalVideoHeight; }
            else return;

            var scale = Math.Max(ActualWidth / sourceWidth, ActualHeight / sourceHeight) * Zoom;
            media.Width = sourceWidth * scale;
            media.Height = sourceHeight * scale;
            SetLeft(media, (ActualWidth - media.Width) * FocusX);
            SetTop(media, (ActualHeight - media.Height) * FocusY);
        }
    }
}
