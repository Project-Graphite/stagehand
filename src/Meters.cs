using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Stagehand
{
    sealed class MeterLook
    {
        public FontFamily ValueFont = Graphite.Mono;
        public FontWeight ValueWeight = FontWeights.SemiBold;
        public double LabelSize = 15, ValueSize = 26, DetailSize = 15, BarHeight = 5;
        public Color LabelColor = Graphite.Muted;
    }

    sealed class Meter
    {
        public readonly TextBlock Label, Value, Detail, Caption;
        public FrameworkElement Root;
        readonly Grid bar;
        readonly ScaleTransform fill = new ScaleTransform(0, 1);
        readonly MeterLook look;

        public Meter(string label, MeterLook look)
        {
            this.look = look;
            Label = Text(look.LabelSize, look.LabelColor, FontWeights.SemiBold);
            Label.Text = label;
            Value = Text(look.ValueSize, Graphite.Ink, look.ValueWeight);
            Value.FontFamily = look.ValueFont;
            Detail = Text(look.DetailSize, Graphite.Muted, FontWeights.Normal);
            Caption = Text(look.DetailSize, Graphite.Muted, FontWeights.Normal);
            bar = new Grid { Height = look.BarHeight };
            bar.Children.Add(new Border { CornerRadius = new CornerRadius(look.BarHeight / 2), Background = Graphite.Brush(Graphite.Ink, 0x22) });
            bar.Children.Add(new Border { CornerRadius = new CornerRadius(look.BarHeight / 2), Background = Graphite.Brush(Graphite.Ink), RenderTransform = fill });
        }

        static TextBlock Text(double size, Color color, FontWeight weight) => new TextBlock
        {
            FontFamily = Graphite.Sans, FontSize = size, FontWeight = weight, Foreground = Graphite.Brush(color), TextTrimming = TextTrimming.CharacterEllipsis
        };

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
            return Root = new StackPanel { Children = { top, under, bar } };
        }

        public FrameworkElement Tile(Brush background, Brush border)
        {
            Value.Margin = new Thickness(0, 8, 0, 2);
            bar.Margin = new Thickness(0, 16, 0, 0);
            return Root = new Border
            {
                Margin = new Thickness(10), Padding = new Thickness(28, 24, 28, 26), CornerRadius = new CornerRadius(18), Background = background, BorderBrush = border, BorderThickness = new Thickness(1),
                Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { Label, Value, Detail, Caption, bar } }
            };
        }

        public bool Compact;
        public bool Details = true;

        public void Set(string value, string detail, string caption, double? fraction, Color tone)
        {
            Value.Text = value;
            Value.Foreground = Graphite.Brush(tone);
            Detail.Text = detail ?? "";
            Caption.Text = caption ?? "";
            Detail.Visibility = Caption.Visibility = Details && !Compact ? Visibility.Visible : Visibility.Collapsed;
            bar.Visibility = Compact ? Visibility.Collapsed : fraction.HasValue ? Visibility.Visible : Visibility.Hidden;
            fill.ScaleX = Math.Max(0, Math.Min(1, fraction ?? 0));
        }
    }

    static class Meters
    {
        public static Meter[] Create(MeterLook look) => new[] { new Meter("CPU", look), new Meter("GPU", look), new Meter("VRAM", look), new Meter("RAM", look) };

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
