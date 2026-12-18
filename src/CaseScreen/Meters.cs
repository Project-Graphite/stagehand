using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Stagehand
{
    sealed class MeterLook
    {
        public FontFamily ValueFont = Graphite.Mono;
        public FontWeight ValueWeight = FontWeights.SemiBold;
        public double LabelSize = 15, ValueSize = 26, DetailSize = 15, BarHeight = 5, GraphHeight = 24;
        public Color LabelColor = Graphite.Muted;
    }

    sealed class Sparkline : FrameworkElement
    {
        const int Length = 60;
        readonly List<double> samples = new List<double>();
        Color tone = Graphite.Ink;

        public double? Ceiling = 1;

        public void Push(double? sample)
        {
            if (!sample.HasValue) return;
            samples.Add(Math.Max(0, sample.Value));
            if (samples.Count > Length) samples.RemoveAt(0);
            InvalidateVisual();
        }

        public void Paint(Color colour)
        {
            if (colour == tone) return;
            tone = colour;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext context)
        {
            if (samples.Count < 2 || ActualWidth <= 0 || ActualHeight <= 0) return;
            var top = Ceiling ?? Math.Max(samples.Max() * 1.15, 0.001);
            double X(int index) => ActualWidth * (index + Length - samples.Count) / (Length - 1);
            double Y(double sample) => ActualHeight * (1 - Math.Min(1, sample / top));
            var line = new StreamGeometry();
            var area = new StreamGeometry();
            using (var path = line.Open())
            using (var fill = area.Open())
            {
                path.BeginFigure(new Point(X(0), Y(samples[0])), false, false);
                fill.BeginFigure(new Point(X(0), ActualHeight), true, true);
                fill.LineTo(new Point(X(0), Y(samples[0])), false, false);
                for (var i = 1; i < samples.Count; i++)
                {
                    path.LineTo(new Point(X(i), Y(samples[i])), true, true);
                    fill.LineTo(new Point(X(i), Y(samples[i])), false, false);
                }
                fill.LineTo(new Point(X(samples.Count - 1), ActualHeight), false, false);
            }
            context.DrawGeometry(Graphite.Brush(tone, 0x2E), null, area);
            context.DrawGeometry(null, new Pen(Graphite.Brush(tone, 0xD0), 2.5) { LineJoin = PenLineJoin.Round }, line);
        }
    }

    sealed class Meter
    {
        const double TileTextWidth = 293;
        public readonly TextBlock Label, Value, Detail, Caption;
        public readonly Sparkline Graph = new Sparkline();
        public FrameworkElement Root;
        readonly Grid bar;
        readonly Grid trend = new Grid();
        readonly ScaleTransform fill = new ScaleTransform(0, 1);
        readonly MeterLook look;

        public Meter(string label, MeterLook look)
        {
            this.look = look;
            Label = Graphite.Text(look.LabelSize, look.LabelColor, FontWeights.SemiBold);
            Label.Text = label;
            Value = Graphite.Text(look.ValueSize, Graphite.Ink, look.ValueWeight);
            Value.FontFamily = look.ValueFont;
            Detail = Graphite.Text(look.DetailSize, Graphite.Muted, FontWeights.Normal);
            Caption = Graphite.Text(look.DetailSize, Graphite.Muted, FontWeights.Normal);
            bar = new Grid { Height = look.BarHeight };
            bar.Children.Add(new Border { CornerRadius = new CornerRadius(look.BarHeight / 2), Background = Graphite.Brush(Graphite.Ink, 0x22) });
            bar.Children.Add(new Border { CornerRadius = new CornerRadius(look.BarHeight / 2), Background = Graphite.Brush(Graphite.Ink), RenderTransform = fill });
            Graph.Height = look.GraphHeight;
            bar.VerticalAlignment = VerticalAlignment.Bottom;
            trend.Children.Add(bar);
            trend.Children.Add(Graph);
        }

        public FrameworkElement Row()
        {
            var top = new DockPanel();
            DockPanel.SetDock(Value, Dock.Right);
            Label.VerticalAlignment = VerticalAlignment.Bottom;
            Label.Margin = new Thickness(0, 0, 0, look.ValueSize * 0.14);
            top.Children.Add(Value);
            top.Children.Add(Label);
            var under = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            DockPanel.SetDock(Detail, Dock.Right);
            Detail.Margin = new Thickness(12, 0, 0, 0);
            under.Children.Add(Detail);
            under.Children.Add(Caption);
            return Root = new StackPanel { Children = { top, under, trend } };
        }

        public Border Tile()
        {
            Value.Margin = new Thickness(0, 8, 0, 2);
            trend.Margin = new Thickness(0, 16, 0, 0);
            Detail.MaxWidth = Caption.MaxWidth = TileTextWidth;
            Detail.HorizontalAlignment = Caption.HorizontalAlignment = HorizontalAlignment.Left;
            var tile = new Border
            {
                MinWidth = TileTextWidth + 56, Margin = new Thickness(10), Padding = new Thickness(28, 24, 28, 26),
                Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Label, Value, Detail, Caption, trend } }
            };
            Root = tile;
            return tile;
        }

        public bool Compact;
        public bool Details = true;
        public bool History;

        public void Set(string value, string detail, string caption, double? fraction, Color tone)
        {
            Value.Text = value;
            Value.Foreground = Graphite.Brush(tone);
            Detail.Text = detail ?? "";
            Caption.Text = caption ?? "";
            Detail.Visibility = Caption.Visibility = Details && !Compact ? Visibility.Visible : Visibility.Collapsed;
            trend.Visibility = Compact ? Visibility.Collapsed : Visibility.Visible;
            bar.Visibility = History ? Visibility.Collapsed : fraction.HasValue ? Visibility.Visible : Visibility.Hidden;
            Graph.Visibility = History ? Visibility.Visible : Visibility.Collapsed;
            Graph.Paint(tone);
            fill.ScaleX = Math.Max(0, Math.Min(1, fraction ?? 0));
        }
    }

    static class Meters
    {
        public static Meter[] Create(MeterLook look) => new[] { new Meter("CPU", look), new Meter("GPU", look), new Meter("VRAM", look), new Meter("RAM", look) };

        public static Meter[] CreateNetwork(MeterLook look)
        {
            var meters = new[] { new Meter("DOWN", look), new Meter("UP", look), new Meter("PING", look) };
            meters[0].Graph.Ceiling = meters[1].Graph.Ceiling = meters[2].Graph.Ceiling = null;
            return meters;
        }

        public static Meter[] CreateFrames(MeterLook look)
        {
            var meters = new[] { new Meter("FPS", look), new Meter("1% LOW", look), new Meter("0.1% LOW", look), new Meter("FRAME TIME", look) };
            foreach (var meter in meters) meter.Graph.Ceiling = null;
            return meters;
        }

        public static void Record(Meter[] meters, FrameReading reading)
        {
            meters[0].Graph.Push(reading.Fps);
            meters[1].Graph.Push(reading.LowOne);
            meters[2].Graph.Push(reading.LowTenth);
            meters[3].Graph.Push(reading.FrameMs);
        }

        public static void Show(Meter[] meters, FrameReading reading, string problem, bool[] enabled, Color ink)
        {
            string Rate(double? fps) => fps?.ToString("0") ?? "—";
            meters[0].Set(Rate(reading.Fps), problem ?? (reading.Fps.HasValue ? "fps" : "nothing measured"), reading.App, null, ink);
            meters[1].Set(Rate(reading.LowOne), "fps", null, null, ink);
            meters[2].Set(Rate(reading.LowTenth), "fps", null, null, ink);
            meters[3].Set(reading.FrameMs?.ToString("0.0") ?? "—", "ms", null, null, ink);
            for (var i = 0; i < meters.Length; i++) meters[i].Root.Visibility = enabled[i] ? Visibility.Visible : Visibility.Collapsed;
        }

        public static Meter[] CreateDrives(MeterLook look)
        {
            var meters = Enumerable.Range(0, DriveMonitor.MaxDrives).Select(i => new Meter("", look)).Concat(new[] { new Meter("READ", look), new Meter("WRITE", look) }).ToArray();
            foreach (var meter in meters.Skip(DriveMonitor.MaxDrives))
            {
                meter.Graph.Ceiling = null;
                meter.History = true;
            }
            return meters;
        }

        public static void Record(Meter[] meters, DriveReading reading)
        {
            meters[DriveMonitor.MaxDrives].Graph.Push(reading.ReadMBps);
            meters[DriveMonitor.MaxDrives + 1].Graph.Push(reading.WriteMBps);
        }

        public static void Show(Meter[] meters, DriveReading reading, bool speed, Color ink)
        {
            for (var i = 0; i < DriveMonitor.MaxDrives; i++)
            {
                var drive = i < reading.Drives.Count ? reading.Drives[i] : null;
                meters[i].Root.Visibility = drive == null ? Visibility.Collapsed : Visibility.Visible;
                if (drive == null) continue;
                var used = drive.TotalGb > 0 ? drive.UsedGb / drive.TotalGb : 0;
                meters[i].Label.Text = drive.Name;
                meters[i].Set((used * 100).ToString("0") + "%", (drive.TotalGb - drive.UsedGb).ToString("0") + " GB free", null, used, used >= 0.9 ? Graphite.Hot : ink);
            }
            meters[DriveMonitor.MaxDrives].Set(Speed(reading.ReadMBps), "MB/s", null, null, ink);
            meters[DriveMonitor.MaxDrives + 1].Set(Speed(reading.WriteMBps), "MB/s", null, null, ink);
            meters[DriveMonitor.MaxDrives].Root.Visibility = meters[DriveMonitor.MaxDrives + 1].Root.Visibility = speed ? Visibility.Visible : Visibility.Collapsed;
        }

        public static void Record(Meter[] meters, HardwareReading reading)
        {
            meters[0].Graph.Push(reading.CpuLoad / 100);
            meters[1].Graph.Push(reading.GpuLoad / 100);
            meters[2].Graph.Push(reading.VramUsedGb / reading.VramTotalGb);
            meters[3].Graph.Push(reading.RamTotalGb > 0 ? reading.RamUsedGb / reading.RamTotalGb : (double?)null);
        }

        public static void Record(Meter[] meters, NetworkReading reading)
        {
            meters[0].Graph.Push(reading.DownMbps);
            meters[1].Graph.Push(reading.UpMbps);
            meters[2].Graph.Push(reading.PingMs);
        }

        public static void Show(Meter[] meters, NetworkReading reading, bool[] enabled, Color ink)
        {
            meters[0].Set(Speed(reading.DownMbps), "Mbit/s", null, null, ink);
            meters[1].Set(Speed(reading.UpMbps), "Mbit/s", null, null, ink);
            var ping = reading.PingMs;
            var loss = reading.LossPercent.HasValue ? "  ·  " + reading.LossPercent.Value.ToString("0") + "% loss" : "";
            meters[2].Set(ping.HasValue ? ping.Value.ToString("0") : "—", (ping.HasValue ? "ms" : "no reply") + loss, null, null, ping >= 200 ? Graphite.Hot : ping >= 100 ? Graphite.Wip : ink);
            for (var i = 0; i < meters.Length; i++) meters[i].Root.Visibility = enabled[i] ? Visibility.Visible : Visibility.Collapsed;
        }

        static string Speed(double? mbps) => !mbps.HasValue ? "—" : mbps.Value.ToString(mbps.Value < 10 ? "0.0" : "0");

        public const int HotGpuTemperature = 85;

        public static void Show(Meter[] meters, HardwareReading reading, bool[] enabled = null, Color? ink = null)
        {
            var text = ink ?? Graphite.Ink;
            meters[0].Set(Percent(reading.CpuLoad), reading.CpuClockGhz?.ToString("0.0' GHz'"), reading.CpuName, reading.CpuLoad / 100, text);
            var temperature = reading.GpuTemperature;
            meters[1].Set(temperature.HasValue ? temperature + "°" : "—", Join(Percent(reading.GpuLoad), reading.GpuPowerWatts?.ToString("0' W'"), reading.GpuFanPercent.HasValue ? "fan " + reading.GpuFanPercent + "%" : null),
                reading.GpuName, reading.GpuLoad / 100, temperature >= HotGpuTemperature ? Graphite.Hot : temperature >= HotGpuTemperature - 10 ? Graphite.Wip : text);
            meters[2].Set(reading.VramUsedGb?.ToString("0.0") ?? "—", reading.VramTotalGb?.ToString("'of '0' GB'"), null, reading.VramUsedGb / reading.VramTotalGb, text);
            meters[3].Set(reading.RamUsedGb.ToString("0.0"), reading.RamTotalGb.ToString("'of '0' GB'"), null, reading.RamTotalGb > 0 ? reading.RamUsedGb / reading.RamTotalGb : (double?)null, text);
            bool On(int index) => enabled == null || enabled[index];
            Visibility Shown(bool present, int index) => present && On(index) ? Visibility.Visible : Visibility.Collapsed;
            meters[0].Root.Visibility = Shown(true, 0);
            meters[1].Root.Visibility = Shown(reading.GpuName != null, 1);
            meters[2].Root.Visibility = Shown(reading.GpuName != null, 2);
            meters[3].Root.Visibility = Shown(true, 3);
        }

        static string Percent(double? value) => value.HasValue ? value.Value.ToString("0") + "%" : "—";

        static string Join(params string[] parts) => string.Join("  ·  ", Array.FindAll(parts, part => part != null));
    }
}
