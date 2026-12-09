using System;
using System.Windows.Media;

namespace Stagehand.Tests
{
    static class AmbientTests
    {
        const int Columns = AmbientZones.Columns, Rows = AmbientZones.Rows;

        static void Add(string name, Action body) => Runner.Add("ambient: " + name, body);

        static byte[] Grid(Func<int, int, Color> colourAt)
        {
            var pixels = new byte[Columns * Rows * 4];
            for (var y = 0; y < Rows; y++)
                for (var x = 0; x < Columns; x++)
                {
                    var colour = colourAt(x, y);
                    var at = (y * Columns + x) * 4;
                    pixels[at] = colour.B;
                    pixels[at + 1] = colour.G;
                    pixels[at + 2] = colour.R;
                }
            return pixels;
        }

        static Color Sample(byte[] pixels, AmbientEdge edge, double from, double to, AmbientCrop? crop = null)
        {
            var rgb = new float[3];
            AmbientZones.Average(pixels, crop ?? AmbientCrop.Full, edge, from, to, rgb, 0);
            return Color.FromRgb((byte)Math.Round(rgb[0]), (byte)Math.Round(rgb[1]), (byte)Math.Round(rgb[2]));
        }

        static readonly Color Dim = Color.FromRgb(120, 120, 120);

        public static void Register()
        {
            Add("device types map to edges", () =>
            {
                Check.Equal(AmbientEdge.Left, AmbientZones.EdgeOf(0), "motherboard");
                Check.Equal(AmbientEdge.Right, AmbientZones.EdgeOf(1), "dram");
                Check.Equal(AmbientEdge.Bottom, AmbientZones.EdgeOf(2), "gpu");
                Check.Equal(AmbientEdge.Top, AmbientZones.EdgeOf(4), "strip");
                Check.Equal(AmbientEdge.Screen, AmbientZones.EdgeOf(3), "cooler");
                Check.Equal(AmbientEdge.Screen, AmbientZones.EdgeOf(99), "unknown");
            });
            Add("edge bands read their own side of the screen", () =>
            {
                var pixels = Grid((x, y) => x < Columns / 2 ? Colors.Red : Colors.Blue);
                Check.Equal(Colors.Red, Sample(pixels, AmbientEdge.Left, 0, 1), "left");
                Check.Equal(Colors.Blue, Sample(pixels, AmbientEdge.Right, 0, 1), "right");
                Check.Colour(Color.FromRgb(128, 0, 128), Sample(pixels, AmbientEdge.Screen, 0, 1), 1, "whole screen");
            });
            Add("top and bottom bands read their own rows", () =>
            {
                var pixels = Grid((x, y) => y < Rows / 2 ? Colors.Green : Colors.White);
                Check.Equal(Colors.Green, Sample(pixels, AmbientEdge.Top, 0, 1), "top");
                Check.Equal(Colors.White, Sample(pixels, AmbientEdge.Bottom, 0, 1), "bottom");
            });
            Add("a strip position picks the matching part of the edge", () =>
            {
                var pixels = Grid((x, y) => Color.FromRgb((byte)(x * 4), 0, 0));
                var first = Sample(pixels, AmbientEdge.Top, 0, 0.25).R;
                var last = Sample(pixels, AmbientEdge.Top, 0.75, 1).R;
                Check.True(first < 40 && last > 200, "expected a dark start and a bright end, got " + first + " and " + last);
            });
            Add("a tiny span still reads at least one cell", () =>
            {
                var pixels = Grid((x, y) => Dim);
                Check.Equal(Dim, Sample(pixels, AmbientEdge.Left, 0.5, 0.5), "empty span");
                Check.Equal(Dim, Sample(pixels, AmbientEdge.Top, 1, 1), "span at the end");
            });
            Add("sampling stays inside the crop", () =>
            {
                var pixels = Grid((x, y) => y < 4 || y >= Rows - 4 ? Colors.Black : Colors.Red);
                var crop = AmbientBars.Detect(pixels);
                Check.Equal(Colors.Red, Sample(pixels, AmbientEdge.Top, 0, 1, crop), "top of the picture");
                Check.Equal(Colors.Red, Sample(pixels, AmbientEdge.Bottom, 0, 1, crop), "bottom of the picture");
            });
            Add("a reversed strip flips the mapping", () =>
            {
                var pixels = Grid((x, y) => x < Columns / 2 ? Colors.Red : Colors.Blue);
                var forward = new AmbientField(new[] { 2 }, new[] { false });
                var backward = new AmbientField(new[] { 2 }, new[] { true });
                forward.Aim(pixels, AmbientCrop.Full, AmbientEdge.Top, 1);
                backward.Aim(pixels, AmbientCrop.Full, AmbientEdge.Top, 1);
                forward.Snap();
                backward.Snap();
                Check.Equal(Colors.Red, forward.Colour(0), "forward first");
                Check.Equal(Colors.Blue, forward.Colour(1), "forward last");
                Check.Equal(Colors.Blue, backward.Colour(0), "backward first");
                Check.Equal(Colors.Red, backward.Colour(1), "backward last");
            });
            Add("a screen zone gives every LED the whole-screen colour", () =>
            {
                var pixels = Grid((x, y) => Colors.Red);
                var field = new AmbientField(new[] { 3, 2 }, new[] { false, true });
                field.Aim(pixels, AmbientCrop.Full, AmbientEdge.Screen, 1);
                field.Snap();
                for (var led = 0; led < 5; led++) Check.Equal(Colors.Red, field.Colour(led), "led " + led);
            });

            Add("saturate leaves grey, black and a boost of one alone", () =>
            {
                var grey = new float[] { 100, 100, 100 };
                AmbientColour.Saturate(grey, 0, 2);
                Check.Equal(100f, grey[0], "grey");
                var black = new float[] { 0, 0, 0 };
                AmbientColour.Saturate(black, 0, 2);
                Check.Equal(0f, black[1], "black");
                var same = new float[] { 200, 150, 100 };
                AmbientColour.Saturate(same, 0, 1);
                Check.Equal(150f, same[1], "boost of one");
            });
            Add("saturate keeps the peak and pushes the others down", () =>
            {
                var rgb = new float[] { 200, 150, 100 };
                AmbientColour.Saturate(rgb, 0, 1.5);
                Check.Equal(200f, rgb[0], "peak");
                Check.Near(125, rgb[1], 0.01, "middle");
                Check.Near(50, rgb[2], 0.01, "low");
            });
            Add("saturate stops at full saturation", () =>
            {
                var rgb = new float[] { 200, 100, 100 };
                AmbientColour.Saturate(rgb, 0, 5);
                Check.Near(0, rgb[1], 0.01, "green");
                Check.Near(0, rgb[2], 0.01, "blue");
            });
            Add("brightness cap scales and never exceeds the colour", () =>
            {
                Check.Equal(Orange, AmbientColour.Cap(Orange, 1), "full");
                Check.Equal(Orange, AmbientColour.Cap(Orange, 1.5), "above one");
                Check.Equal(Color.FromRgb(100, 50, 25), AmbientColour.Cap(Orange, 0.5), "half");
                Check.Equal(Colors.Black, AmbientColour.Cap(Orange, 0), "zero");
                Check.Equal(Colors.Black, AmbientColour.Cap(Orange, -1), "negative");
            });

            Add("smoothing moves a time constant of the way each step", () =>
            {
                var field = Single(Colors.White);
                field.Settle(0.25, 0.25);
                Check.Near(255 * (1 - Math.Exp(-1)), field.Colour(0).R, 1, "one time constant");
            });
            Add("smoothing converges without overshoot", () =>
            {
                var field = Single(Colors.White);
                var last = 0;
                for (var frame = 0; frame < 600; frame++)
                {
                    field.Settle(1 / 60.0, 0.25);
                    var value = field.Colour(0).R;
                    Check.True(value >= last && value <= 255, "frame " + frame + " went from " + last + " to " + value);
                    last = value;
                }
                Check.Equal(255, last, "settled");
            });
            Add("smoothing damps a flicker", () =>
            {
                var bright = Grid((x, y) => Colors.White);
                var dark = Grid((x, y) => Colors.Black);
                var field = new AmbientField(new[] { 1 }, new[] { false });
                float low = 255, high = 0;
                for (var frame = 0; frame < 300; frame++)
                {
                    field.Aim(frame % 2 == 0 ? bright : dark, AmbientCrop.Full, AmbientEdge.Screen, 1);
                    field.Settle(1 / 60.0, 0.5);
                    if (frame < 120) continue;
                    low = Math.Min(low, field.Colour(0).R);
                    high = Math.Max(high, field.Colour(0).R);
                }
                Check.True(high - low < 10, "output swung " + (high - low) + " while the screen flickered full range");
            });
            Add("a zero time constant jumps straight to the target", () =>
            {
                var field = Single(Colors.White);
                field.Settle(1 / 60.0, 0.0001);
                Check.Equal(Colors.White, field.Colour(0), "jumped");
            });
            Add("darken fades back to black", () =>
            {
                var field = Single(Colors.White);
                field.Snap();
                field.Darken();
                field.Settle(5, 0.25);
                Check.Equal(Colors.Black, field.Colour(0), "black");
            });

            Add("letterbox bars are cropped", () =>
            {
                var crop = AmbientBars.Detect(Grid((x, y) => y < 5 || y >= Rows - 5 ? Colors.Black : Colors.White));
                Check.Equal(5, crop.Y, "top");
                Check.Equal(Rows - 10, crop.Height, "height");
                Check.Equal(0, crop.X, "left");
                Check.Equal(Columns, crop.Width, "width");
            });
            Add("pillarbox bars are cropped", () =>
            {
                var crop = AmbientBars.Detect(Grid((x, y) => x < 8 || x >= Columns - 8 ? Colors.Black : Colors.White));
                Check.Equal(8, crop.X, "left");
                Check.Equal(Columns - 16, crop.Width, "width");
                Check.Equal(Rows, crop.Height, "height");
            });
            Add("a full picture is not cropped", () => Check.True(AmbientBars.Detect(Grid((x, y) => Dim)).Same(AmbientCrop.Full), "expected the full frame"));
            Add("subtitles inside a bar do not defeat detection", () =>
            {
                var crop = AmbientBars.Detect(Grid((x, y) => (y < 5 || y >= Rows - 5) && !(y == Rows - 2 && x == 30) ? Colors.Black : Colors.White));
                Check.Equal(5, crop.Y, "top");
                Check.Equal(Rows - 10, crop.Height, "height");
            });
            Add("a black screen cannot be cropped away", () =>
            {
                var crop = AmbientBars.Detect(Grid((x, y) => Colors.Black));
                Check.True(crop.Width >= Columns / 3 && crop.Height >= Rows / 3, "cropped to " + crop.Width + " x " + crop.Height);
            });
            Add("a new crop needs confirming, but a wider one applies at once", () =>
            {
                var bars = new AmbientBars();
                var boxed = Grid((x, y) => y < 5 || y >= Rows - 5 ? Colors.Black : Colors.White);
                var open = Grid((x, y) => Colors.White);
                Check.True(bars.Observe(boxed, 3).Same(AmbientCrop.Full), "first sighting");
                Check.True(bars.Observe(boxed, 3).Same(AmbientCrop.Full), "second sighting");
                Check.Equal(5, bars.Observe(boxed, 3).Y, "third sighting");
                Check.True(bars.Observe(open, 3).Same(AmbientCrop.Full), "bars gone");
            });
        }

        static readonly Color Orange = Color.FromRgb(200, 100, 50);

        static AmbientField Single(Color target)
        {
            var field = new AmbientField(new[] { 1 }, new[] { false });
            field.Aim(Grid((x, y) => target), AmbientCrop.Full, AmbientEdge.Screen, 1);
            return field;
        }
    }
}
