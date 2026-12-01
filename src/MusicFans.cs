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

    sealed class MusicBeat
    {
        const int Rate = 50, Window = 8 * Rate, Fastest = Rate * 60 / 150, Slowest = Rate * 60 / 72;
        readonly double[] envelope = new double[Window], strengths = new double[4];
        long bin = -1, downbeat;
        double estimateAt, candidate;
        int agreed;

        public double Period { get; private set; } = 0.5;

        public double Next { get; private set; }

        public long Count { get; private set; }

        public double Confidence { get; private set; }

        public bool Steady { get; private set; }

        public double At(long beat) => Next + (beat - Count) * Period;

        public bool IsDownbeat(long beat) => (beat - downbeat) % 4 == 0;

        public void Update(double now, double flux)
        {
            var current = (long)(now * Rate);
            if (bin < 0)
            {
                bin = current;
                Next = now + Period;
            }
            while (bin < current) envelope[++bin % Window] = 0;
            envelope[bin % Window] = Math.Max(envelope[bin % Window], flux);
            while (now >= Next)
            {
                var slot = (int)((Count + 3) % 4);
                strengths[slot] = 0.85 * strengths[slot] + Around(Next - Period);
                Next += Period;
                Count++;
            }
            if (now < estimateAt || bin < Window) return;
            estimateAt = now + 0.5;
            Estimate(now);
        }

        double Around(double time)
        {
            var centre = (long)(time * Rate);
            var strength = 0.0;
            for (var at = Math.Max(Math.Max(0, bin - Window + 1), centre - 2); at <= Math.Min(bin, centre + 2); at++) strength = Math.Max(strength, envelope[at % Window]);
            return strength;
        }

        double Score(int lag, double mean)
        {
            var sum = 0.0;
            for (var at = bin - Window + 1 + lag; at <= bin; at++) sum += (envelope[at % Window] - mean) * (envelope[(at - lag) % Window] - mean);
            return sum;
        }

        void Estimate(double now)
        {
            var mean = envelope.Average();
            var scores = new double[2 * Slowest + 3];
            for (var lag = Fastest - 1; lag < scores.Length; lag++) scores[lag] = Score(lag, mean);
            var best = Fastest;
            for (var lag = Fastest; lag <= Slowest; lag++)
                if (Preferred(lag, scores) > Preferred(best, scores)) best = lag;
            var energy = Score(0, mean);
            Confidence += ((energy > 0 ? scores[best] / energy : 0) - Confidence) * 0.15;
            Steady = Confidence > (Steady ? 0.1 : 0.15);
            if (!Steady) return;
            var curve = scores[best - 1] - 2 * scores[best] + scores[best + 1];
            var period = (best + (curve < 0 ? 0.5 * (scores[best - 1] - scores[best + 1]) / curve : 0)) / Rate;
            if (Math.Abs(period / Period - 1) < 0.06) Period += (period - Period) * 0.3;
            else if (Math.Abs(period / candidate - 1) >= 0.06) agreed = 0;
            else if (++agreed >= 12) Period = period;
            candidate = period;
            var phase = 0;
            var phaseScore = -1.0;
            for (var offset = 0; offset < Period * Rate; offset++)
            {
                var sum = 0.0;
                for (var beat = 0; ; beat++)
                {
                    var at = bin - offset - (long)Math.Round(beat * Period * Rate);
                    if (at <= bin - Window) break;
                    sum += envelope[at % Window] * Math.Pow(0.9, beat);
                }
                if (sum > phaseScore)
                {
                    phaseScore = sum;
                    phase = offset;
                }
            }
            var last = (bin - phase) / (double)Rate;
            var error = last + Period * (Math.Floor((now - last) / Period) + 1) - Next;
            Next += 0.5 * (error - Period * Math.Round(error / Period));
            var strongest = Array.IndexOf(strengths, strengths.Max());
            if (strengths[strongest] > 1.25 * strengths[downbeat]) downbeat = strongest;
        }

        static double Preferred(int lag, double[] scores) => (scores[lag] + scores[2 * lag]) * Math.Exp(-0.25 * Math.Pow(Math.Log(lag / (Rate * 0.5), 2), 2));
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
