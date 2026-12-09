using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;

namespace Stagehand
{
    sealed class MusicLights : LightLoop
    {
        const int Bands = 32;
        const double TravelSeconds = 0.55;
        readonly Settings settings;
        readonly Func<string> mode;
        readonly Func<Color> accent;
        readonly List<double[]> pulses = new List<double[]>();
        readonly MusicAnalysis analysis = new MusicAnalysis(Bands);
        readonly MusicEnergy energy = new MusicEnergy();
        readonly MusicBeat beat = new MusicBeat();
        static readonly int[] AutoEffects = { 4, 6, 5, 21 }, AutoSpeeds = { 1, 2, 4, 5 }, Restarting = { 1, 8, 9, 11, 12 };
        const double FanLead = 1, FanGap = 1.2, AccentGap = 0.2, AccentLength = 0.25;
        AudioSpectrum spectrum;
        Stage next, last;
        int wantedBefore;
        double now, peak, cycle, fanAt, accentAt;
        bool fromProfile, classic, animated, fanDue, coolerDue, fanTick, coolerTick, accented, landed;
        string fanStyle, style;
        Color tint;

        sealed class Stage
        {
            public readonly int Section, Speed, Phrase;
            public readonly double Start, At;

            public Stage(int section, int speed, int phrase, double start, double at)
            {
                Section = section;
                Speed = speed;
                Phrase = phrase;
                Start = start;
                At = at;
            }
        }

        public MusicLights(OpenRgbClient client, Settings settings, string lighting, LightingProfile profile, Dictionary<string, DeviceWhite> whites, Func<string> mode, Func<Color> accent, bool withFans)
            : base(client, lighting, profile, whites, "music", LConnect.OpenRgbIds(lighting), withFans ? LConnect.DeviceIds(lighting).Where(id => id == "HS2" || id.Contains(":")).ToList() : new List<string>())
        {
            this.settings = settings;
            this.mode = mode;
            this.accent = accent;
            Begin();
        }

        public double BeatLevel => Math.Max(Math.Pow(analysis.Bass, 1.5), analysis.Beat);

        public Color? Shade => settings.MusicSyncColor == "Rainbow" || (!classic && !fromProfile) ? tint : (Color?)null;

        protected override void Open() => spectrum = new AudioSpectrum(Bands);

        protected override void Close() => spectrum.Stop();

        protected override void Update(double now, double dt)
        {
            this.now = now;
            spectrum.Update();
            Listen(spectrum.Decibels, dt);
            cycle = (cycle + dt * 40) % 360;
            style = mode();
            var source = settings.MusicSyncColor;
            fromProfile = source == "Profile";
            classic = source == "Default" || source == "Rainbow";
            tint = source == "Rainbow" ? Hue(cycle, 1) : accent();
            Plan();
        }

        void Listen(double[] decibels, double dt)
        {
            analysis.Sensitivity = settings.MusicSyncSensitivity;
            analysis.Release = settings.MusicSyncSmoothing / 0.12;
            analysis.Update(decibels, dt);
            if (analysis.Onset > 0) pulses.Add(new[] { 0.0, 0.55 + 0.45 * analysis.Onset });
            foreach (var pulse in pulses) pulse[0] += dt / TravelSeconds;
            pulses.RemoveAll(pulse => pulse[0] > 1.3);
            peak = Math.Max(analysis.Loudness, peak - dt * 0.45);
            energy.Update(analysis, dt);
            beat.Update(now, analysis.Flux);
        }

        void Plan()
        {
            if (now >= fanAt)
            {
                Decide(now + FanLead);
                fanAt = Landing(now + FanLead + FanGap) - FanLead;
                fanDue = true;
            }
            if (!landed && now >= next.At)
            {
                landed = true;
                coolerDue = true;
            }
            if (analysis.Onset > 0 && now - accentAt >= AccentGap)
            {
                accentAt = now;
                accented = coolerDue = true;
            }
            else if (accented && now - accentAt >= AccentLength)
            {
                accented = false;
                coolerDue = true;
            }
        }

        void Decide(double land)
        {
            var wanted = energy.Drop ? 3 : energy.Bucket;
            var bar = beat.Steady ? 4 * beat.Period : 2;
            var keep = next != null && (wanted == next.Section || !(energy.Drop && next.Section != 3) && (land - next.Start < 16 * bar || wanted != wantedBefore));
            wantedBefore = wanted;
            last = next;
            next = keep ? new Stage(next.Section, next.Speed, (int)((land - next.Start) / (4 * bar) + 0.01), next.Start, land) : new Stage(wanted, SpeedOf(wanted), 0, land, land);
            landed = false;
        }

        int SpeedOf(int section)
        {
            if (!beat.Steady) return AutoSpeeds[section];
            var bpm = 60 / beat.Period;
            return Math.Max(1, Math.Min(5, (bpm < 90 ? 2 : bpm < 110 ? 3 : bpm < 135 ? 4 : 5) + (section == 0 ? -1 : section == 3 ? 1 : 0)));
        }

        double Landing(double after)
        {
            if (!beat.Steady) return after + 2;
            var index = beat.Count + (long)Math.Ceiling((after - beat.Next) / beat.Period);
            while (!beat.IsDownbeat(index)) index++;
            return beat.At(index);
        }

        protected override void BeginAmbient()
        {
            animated = settings.MusicSyncFanStyle == "Animated";
            if (settings.MusicSyncFanStyle != fanStyle)
            {
                fanStyle = settings.MusicSyncFanStyle;
                ForgetLooks();
            }
            fanTick = fanDue;
            coolerTick = coolerDue;
            fanDue = coolerDue = false;
        }

        protected override double Tolerance(Glow glow) => animated ? 0.12 : glow.Cooler ? 0.15 : 0.08;

        protected override FanLook LookOf(Glow glow)
        {
            if (!(glow.Cooler ? coolerTick : fanTick)) return null;
            var shown = glow.Cooler && last != null && now < next.At ? last : next;
            var colour = Gain(glow.Setting, WhiteCorrection.Correct(glow.White, fromProfile && glow.Palette != null ? glow.Palette[shown.Phrase % glow.Palette.Length] : tint));
            var follow = energy.Follow;
            if (!animated) return new FanLook(3, 0, 0, new[] { Cap(Lit(colour, settings.MusicSyncFanIntensity * (!glow.Cooler ? 0.12 + 0.88 * follow : accented ? 1 : 0.15 + 0.45 * follow), 0)) });
            var info = LightingEffects.All.FirstOrDefault(effect => effect.Id == settings.MusicSyncFanEffect) ?? LightingEffects.Find(AutoEffects[shown.Section]);
            int Level(double strength) => Math.Max(2, Math.Min(5, (int)Math.Round(1 + 4 * Math.Min(1, strength) * settings.MusicSyncBrightness)));
            var level = Level(settings.MusicSyncFanIntensity * (energy.Drop ? 1 : 0.3 + 0.7 * energy.Level));
            if (glow.Cooler && !Restarting.Contains(info.Id)) level = accented ? Level(settings.MusicSyncFanIntensity) : Math.Max(2, level - 2);
            return new FanLook(info.Id, info.Speed ? shown.Speed : 3, level, MusicColours.Palette(colour, info.Colors.Length));
        }

        protected override void Paint(OpenRgbDevice device)
        {
            var at = 22;
            for (var zone = 0; zone < device.Zones.Count; zone++)
            {
                var leds = device.Zones[zone];
                for (var led = 0; led < leds; led++, at += 4)
                {
                    var place = (led + 0.5) / leds;
                    if (device.Reverse[zone]) place = 1 - place;
                    var shade = fromProfile && device.Palette != null ? MusicColours.Gradient(device.Palette, place) : tint;
                    var colour = Cap(Correct(device.Setting, WhiteCorrection.Correct(device.White, leds == 1 ? Pulse(shade) : Colour(style, shade, place, leds)), device.Warmth[zone]));
                    device.Packet[at] = colour.R;
                    device.Packet[at + 1] = colour.G;
                    device.Packet[at + 2] = colour.B;
                }
            }
        }

        Color Colour(string style, Color tint, double place, int leds)
        {
            if (style == "Pulse") return Pulse(tint);
            if (style == "Wave")
            {
                var glow = 0.5 * analysis.Bass * Math.Exp(-place * place / 0.03);
                foreach (var pulse in pulses) glow += pulse[1] * Math.Exp(-(place - pulse[0]) * (place - pulse[0]) / 0.012);
                return Lit(tint, 0.05 + 0.95 * Math.Min(1, glow), Math.Max(0, glow - 0.75));
            }
            if (style == "Meter")
            {
                if (Math.Abs(place - peak) < 0.6 / leds) return Lit(tint, 1, 0.8);
                return place <= analysis.Loudness ? Lit(tint, 0.35 + 0.65 * place, 0.3 * analysis.Beat) : Lit(tint, 0.03, 0);
            }
            var first = (int)Math.Floor((place - 0.5 / leds) * Bands + 1e-9);
            var last = (int)Math.Ceiling((place + 0.5 / leds) * Bands - 1e-9) - 1;
            var level = 0.0;
            for (var band = Math.Max(0, first); band <= Math.Min(Bands - 1, Math.Max(first, last)); band++) level = Math.Max(level, analysis.Bands[band]);
            var strength = 0.02 + 0.98 * level * level;
            return classic ? Hue(place * 280, strength) : Lit(tint, strength, 0);
        }

        Color Pulse(Color tint) => Lit(tint, 0.06 + 0.94 * Math.Max(Math.Pow(analysis.Bass, 1.5), analysis.Beat), 0.25 * analysis.Beat);

        Color Cap(Color colour)
        {
            var cap = settings.MusicSyncBrightness;
            return cap >= 1 ? colour : Color.FromRgb((byte)(colour.R * cap), (byte)(colour.G * cap), (byte)(colour.B * cap));
        }

        static Color Lit(Color tint, double brightness, double white)
        {
            byte Channel(byte value) => (byte)(Math.Min(1, brightness) * (value + (255 - value) * Math.Min(1, white)));
            return Color.FromRgb(Channel(tint.R), Channel(tint.G), Channel(tint.B));
        }

        static Color Hue(double degrees, double brightness)
        {
            var sector = degrees / 60;
            var rising = sector - Math.Floor(sector);
            double r, g, b;
            switch ((int)sector % 6)
            {
                case 0: r = 1; g = rising; b = 0; break;
                case 1: r = 1 - rising; g = 1; b = 0; break;
                case 2: r = 0; g = 1; b = rising; break;
                case 3: r = 0; g = 1 - rising; b = 1; break;
                case 4: r = rising; g = 0; b = 1; break;
                default: r = 1; g = 0; b = 1 - rising; break;
            }
            return Color.FromRgb((byte)(r * brightness * 255), (byte)(g * brightness * 255), (byte)(b * brightness * 255));
        }
    }

    sealed class MusicSync
    {
        readonly Settings settings;
        readonly LyricsWindow window;
        readonly CaseLighting lighting;
        readonly Func<CaseSwitches> switches;
        readonly GlitchSync glitch;
        readonly Func<Task> stopAmbient;
        MusicLights lights;
        bool starting, withFans;
        string lastFailure;
        DateTime playedAt = DateTime.MinValue;

        public MusicSync(Settings settings, LyricsWindow window, CaseLighting lighting, Func<CaseSwitches> switches, GlitchSync glitch, Func<Task> stopAmbient)
        {
            this.stopAmbient = stopAmbient;
            this.settings = settings;
            this.window = window;
            this.lighting = lighting;
            this.switches = switches;
            this.glitch = glitch;
            settings.Changed += Check;
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            tick.Tick += (s, e) => Check();
            tick.Start();
        }

        public bool Wanted { get; private set; }

        public MusicLights Lights => lights;

        public void Check()
        {
            if (window.Player.IsPlaying) playedAt = DateTime.UtcNow;
            if (lights != null && (lights.Failed || withFans != settings.MusicSyncFans)) _ = Stop();
            Wanted = settings.MusicSync && !switches().LightsOff && !lighting.Overriding && (DateTime.UtcNow - playedAt).TotalSeconds < 4;
            if (Wanted && lights == null && !starting)
            {
                Start(Task.WhenAll(glitch.Stop(), stopAmbient()));
            }
            else if (!Wanted && lights != null) _ = Stop();
        }

        public async Task Stop()
        {
            if (lights == null) return;
            var stopped = lights.Stop();
            lights = null;
            starting = true;
            try
            {
                await stopped;
            }
            finally
            {
                starting = false;
            }
            lighting.Syncing = false;
            _ = lighting.Reapply();
        }

        async void Start(Task glitchStopped)
        {
            starting = true;
            try
            {
                await glitchStopped;
                await lighting.Refresh();
                if (!await LConnect.Available()) return;
                var client = await Task.Run(() => new OpenRgbClient());
                try
                {
                    var snapshot = CaseLighting.TakeSnapshot();
                    var profile = LightingProfiles.Load().Active;
                    var whites = await LightingProfiles.WhitesAsync(profile);
                    withFans = settings.MusicSyncFans;
                    lighting.Syncing = true;
                    lights = new MusicLights(client, settings, snapshot, profile, whites, () => settings.MusicSyncMode, () => settings.MusicSyncColor == "Cover" || settings.MusicSyncColor == "Profile" ? window.CoverAccent : Graphite.ParseColor(settings.MusicSyncColor, window.SceneAccent), withFans);
                    lastFailure = null;
                }
                catch
                {
                    lighting.Syncing = false;
                    client.Dispose();
                    throw;
                }
            }
            catch (Exception error) when (error is SocketException || error is IOException || error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException)
            {
                if (error.Message != lastFailure) Log.Write("music sync: " + error.Message);
                lastFailure = error.Message;
            }
            finally
            {
                starting = false;
            }
        }
    }
}
