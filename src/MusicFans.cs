using System;
using System.Linq;
using System.Windows.Media;

namespace Stagehand
{
    sealed class FanLook
    {
        public readonly int Effect, Speed, Brightness;
        public readonly Color[] Colours;

        public FanLook(int effect, int speed, int brightness, Color[] colours)
        {
            Effect = effect;
            Speed = speed;
            Brightness = brightness;
            Colours = colours;
        }

        public bool Near(FanLook other, double tolerance) =>
            Effect == other.Effect && Speed == other.Speed && Brightness == other.Brightness && Colours.Length == other.Colours.Length
            && Colours.Zip(other.Colours, (a, b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)))).All(difference => difference < tolerance * 255);
    }

    sealed class MusicEnergy
    {
        static readonly double[] Edges = { 0.3, 0.5, 0.7 };
        const double Margin = 0.04, DwellSeconds = 3, DropSeconds = 4;
        double slow, fast, onsets, sinceChange = DwellSeconds, dropLeft;

        public int Bucket { get; private set; }

        public double Level => slow;

        public double Follow => fast;

        public bool Drop => dropLeft > 0;

        public void Update(MusicAnalysis analysis, double dt)
        {
            slow += (analysis.Loudness - slow) * (1 - Math.Exp(-dt / 3));
            fast += (analysis.Loudness - fast) * (1 - Math.Exp(-dt / 0.8));
            onsets = onsets * Math.Exp(-dt / 4) + (analysis.Onset > 0 ? 1 : 0);
            var energy = Math.Min(1, 0.65 * slow + 0.35 * onsets / 14);
            var wanted = Bucket;
            while (wanted < Edges.Length && energy > Edges[wanted] + Margin) wanted++;
            while (wanted > 0 && energy < Edges[wanted - 1] - Margin) wanted--;
            sinceChange += dt;
            if (wanted != Bucket && sinceChange >= DwellSeconds)
            {
                Bucket = wanted;
                sinceChange = 0;
            }
            dropLeft = Math.Max(0, dropLeft - dt);
            if (dropLeft == 0 && fast - slow > 0.3 && analysis.Beat > 0.4) dropLeft = DropSeconds;
        }

    }

    static class MusicColours
    {
        public static Color[] Palette(Color colour, int count)
        {
            var colours = new Color[count];
            for (var index = 0; index < count; index++)
                colours[index] = index == 0 ? colour : count == 2 ? Mix(colour, Colors.White, 0.6) : Rotate(colour, 360.0 * index / count);
            return colours;
        }

        public static Color Gradient(Color[] palette, double place)
        {
            var at = place * (palette.Length - 1);
            var from = (int)at;
            return from + 1 >= palette.Length ? palette[from] : Mix(palette[from], palette[from + 1], at - from);
        }

        static Color Mix(Color from, Color to, double amount) =>
            Color.FromRgb((byte)(from.R + (to.R - from.R) * amount), (byte)(from.G + (to.G - from.G) * amount), (byte)(from.B + (to.B - from.B) * amount));

        static Color Rotate(Color colour, double degrees)
        {
            var cos = Math.Cos(degrees * Math.PI / 180);
            var sin = Math.Sin(degrees * Math.PI / 180);
            byte Channel(double red, double green, double blue) => (byte)Math.Max(0, Math.Min(255, colour.R * red + colour.G * green + colour.B * blue));
            return Color.FromRgb(
                Channel(0.299 + 0.701 * cos + 0.168 * sin, 0.587 - 0.587 * cos + 0.330 * sin, 0.114 - 0.114 * cos - 0.497 * sin),
                Channel(0.299 - 0.299 * cos - 0.328 * sin, 0.587 + 0.413 * cos + 0.035 * sin, 0.114 - 0.114 * cos + 0.292 * sin),
                Channel(0.299 - 0.300 * cos + 1.250 * sin, 0.587 - 0.588 * cos - 1.050 * sin, 0.114 + 0.886 * cos - 0.203 * sin));
        }
    }
}
