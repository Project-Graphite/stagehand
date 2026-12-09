using System;
using System.Linq;

namespace Stagehand
{
    sealed class MusicAnalysis
    {
        const double Range = 24, FloorDecibels = -105, PeakFall = 8, QuietestBand = 22;
        public double Sensitivity = 1, Release = 1;
        const int BassBands = 10, KickBands = 8;
        readonly double[] bands, peaks, kickNow, kickBefore, kickEarlier;
        readonly Meter loudness = new Meter(9, 1.5), bass = new Meter(12, 2);
        double fluxMean, fluxVariance = 1, sinceOnset = 1;

        public MusicAnalysis(int bandCount)
        {
            bands = new double[bandCount];
            peaks = Enumerable.Repeat(FloorDecibels, bandCount).ToArray();
            kickNow = new double[KickBands];
            kickBefore = new double[KickBands];
            kickEarlier = new double[KickBands];
        }

        public double[] Bands => bands;

        public double Loudness => loudness.Value;

        public double Bass => bass.Value;

        public double Beat { get; private set; }

        public double Onset { get; private set; }

        public double Flux { get; private set; }

        public void Update(double[] decibels, double dt)
        {
            var topPeak = peaks.Max();
            for (var band = 0; band < bands.Length; band++)
            {
                peaks[band] = Math.Max(Math.Max(decibels[band], peaks[band] - PeakFall * dt), FloorDecibels);
                var ceiling = Math.Max(peaks[band], topPeak - QuietestBand);
                var range = Range * Sensitivity;
                var target = Math.Max(0, Math.Min(1, (decibels[band] - ceiling + range) / range));
                bands[band] += (target - bands[band]) * (1 - Math.Exp(-dt / (target > bands[band] ? 0.015 : 0.12 * Release)));
            }
            loudness.Update(Power(decibels, decibels.Length), dt, Sensitivity, Release);
            bass.Update(Power(decibels, BassBands), dt, Sensitivity, Release);
            DetectOnset(decibels, dt);
        }

        void DetectOnset(double[] decibels, double dt)
        {
            Array.Copy(kickBefore, kickEarlier, KickBands);
            Array.Copy(kickNow, kickBefore, KickBands);
            Array.Copy(decibels, kickNow, KickBands);
            var flux = Enumerable.Range(0, KickBands).Average(band => Math.Max(0, kickNow[band] - kickEarlier[band]));
            sinceOnset += dt;
            Flux = flux;
            Onset = 0;
            if (flux > fluxMean + 1.8 * Math.Sqrt(fluxVariance) + 2.5 && sinceOnset > 0.14)
            {
                Onset = Math.Min(1, 0.45 + 0.1 * (flux - fluxMean) / (Math.Sqrt(fluxVariance) + 1));
                sinceOnset = 0;
            }
            var follow = 1 - Math.Exp(-dt / 1.2);
            fluxMean += (flux - fluxMean) * follow;
            fluxVariance += (Math.Pow(flux - fluxMean, 2) - fluxVariance) * follow;
            Beat = Math.Max(Beat * Math.Exp(-dt * 7), Onset);
        }

        static double Power(double[] decibels, int count) => 10 * Math.Log10(decibels.Take(count).Sum(level => Math.Pow(10, level / 10)) + 1e-18);

        sealed class Meter
        {
            readonly double range, fall;
            double peak = FloorDecibels;

            public Meter(double range, double fall)
            {
                this.range = range;
                this.fall = fall;
            }

            public double Value { get; private set; }

            public void Update(double decibels, double dt, double sensitivity, double release)
            {
                peak = Math.Max(Math.Max(decibels, peak - fall * dt), FloorDecibels);
                var scaled = range * sensitivity;
                var target = Math.Max(0, Math.Min(1, (decibels - peak + scaled) / scaled));
                Value += (target - Value) * (1 - Math.Exp(-dt / (target > Value ? 0.03 : 0.15 * release)));
            }
        }
    }
}
