using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;

namespace Stagehand
{
    sealed class GlitchMoment
    {
        public Color? Flash, Strobe, Tear;
        public bool Dark;
        public double StrobeFrom, StrobeTo, TearFrom, TearTo, TearShift;
    }

    sealed class GlitchField
    {
        sealed class Streak
        {
            public double Born, Life, Start, Velocity, Tail, Spread;
            public int Colour;
        }

        sealed class Ring
        {
            public double Born, Life, Centre, Speed;
            public int Colour;
        }

        const double BaseLevel = 0.6;
        static readonly float[] White = { 255, 255, 255 };
        readonly Random own = new Random();
        readonly Random shared;
        readonly float[] palette = new float[9];
        readonly float[] scratch;
        readonly List<Streak> streaks = new List<Streak>();
        readonly List<Ring> rings = new List<Ring>();
        readonly double speedFactor, amountFactor, level, direction;
        double nextStreak, nextRing, nextFlicker, nextTear, nextBurst;
        double dropoutUntil, dropoutDensity, tearUntil, tearFrom, tearTo, tearShift;
        double flashUntil, flashGapUntil, freezeUntil, strobeUntil, strobeStart, strobeRate, strobeFrom, strobeTo;
        int flashColour;
        public readonly float[] Output;

        public GlitchField(EffectSetting setting, Color[] colours, int maxLeds, int seed)
        {
            shared = new Random(seed);
            for (var index = 0; index < 3; index++)
            {
                palette[index * 3] = colours[index].R;
                palette[index * 3 + 1] = colours[index].G;
                palette[index * 3 + 2] = colours[index].B;
            }
            speedFactor = Math.Pow(1.45, setting.Speed - 3);
            amountFactor = Math.Pow(1.6, setting.Amount - 3);
            level = (setting.Brightness - 1) / 4.0;
            direction = setting.Direction == 1 ? -1 : 1;
            Output = new float[maxLeds * 3];
            scratch = new float[maxLeds * 3];
            nextStreak = 0.3 + own.NextDouble();
            nextRing = 0.8 + 2 * own.NextDouble();
            nextFlicker = 1 + 2 * own.NextDouble();
            nextTear = 2 + 3 * own.NextDouble();
            nextBurst = 1.5 + Gap(shared, 0.28 * speedFactor * amountFactor);
        }

        static double Gap(Random random, double rate) => -Math.Log(1 - random.NextDouble()) / rate;

        static uint Hash(int led, int bucket)
        {
            var hash = (uint)(led * 374761393 + bucket * 668265263);
            hash = (hash ^ (hash >> 13)) * 1274126177;
            return hash ^ (hash >> 16);
        }

        public bool Advance(double now)
        {
            if (now >= nextStreak)
            {
                var speed = (0.7 + 0.9 * own.NextDouble()) * Math.Sqrt(speedFactor);
                var sign = own.NextDouble() < 0.2 ? -direction : direction;
                var tail = 0.22 + 0.25 * own.NextDouble();
                streaks.Add(new Streak { Born = now, Life = (1.2 + 3.3 * tail) / speed, Start = sign > 0 ? -0.1 : 1.1, Velocity = sign * speed, Tail = tail, Spread = 0.8 + 0.6 * own.NextDouble(), Colour = own.NextDouble() < 0.7 ? 1 : 2 });
                nextStreak = now + 0.35 + Gap(own, 0.45 * speedFactor);
            }
            if (now >= nextRing)
            {
                rings.Add(new Ring { Born = now, Life = 0.9 + 0.5 * own.NextDouble(), Centre = own.NextDouble(), Speed = (0.5 + 0.7 * own.NextDouble()) * Math.Sqrt(speedFactor), Colour = own.NextDouble() < 0.6 ? 2 : 1 });
                nextRing = now + 0.5 + Gap(own, 0.28 * speedFactor);
            }
            if (now >= nextFlicker)
            {
                dropoutUntil = now + 0.15 + 0.25 * own.NextDouble();
                dropoutDensity = Math.Min(0.8, (0.15 + 0.3 * own.NextDouble()) * Math.Sqrt(amountFactor));
                nextFlicker = dropoutUntil + Gap(own, 0.4 * speedFactor * amountFactor);
            }
            if (now >= nextTear)
            {
                tearUntil = now + 0.07 + 0.15 * own.NextDouble();
                tearFrom = 0.6 * own.NextDouble();
                tearTo = tearFrom + 0.2 + 0.3 * own.NextDouble();
                tearShift = (0.08 + 0.17 * own.NextDouble()) * (own.NextDouble() < 0.5 ? -1 : 1);
                nextTear = tearUntil + Gap(own, 0.3 * speedFactor * amountFactor);
            }
            if (now >= nextBurst) Burst(now);
            for (var index = streaks.Count - 1; index >= 0; index--)
                if (now - streaks[index].Born > streaks[index].Life) streaks.RemoveAt(index);
            for (var index = rings.Count - 1; index >= 0; index--)
                if (now - rings[index].Born > rings[index].Life) rings.RemoveAt(index);
            return now >= freezeUntil;
        }

        void Burst(double now)
        {
            var pick = shared.NextDouble();
            if (pick < 0.25)
            {
                strobeStart = now;
                strobeRate = 7 + 4 * shared.NextDouble();
                strobeUntil = now + (4 + 4 * shared.NextDouble()) / strobeRate;
                var whole = shared.NextDouble() < 0.5;
                strobeFrom = whole ? 0 : 0.5 * shared.NextDouble();
                strobeTo = whole ? 1 : strobeFrom + 0.3 + 0.2 * shared.NextDouble();
            }
            else if (pick < 0.57)
            {
                flashUntil = now + 0.035 + 0.05 * shared.NextDouble();
                flashGapUntil = flashUntil + 0.05 + 0.08 * shared.NextDouble();
                flashColour = shared.NextDouble() < 0.7 ? 2 : 1;
            }
            else freezeUntil = now + 0.09 + 0.17 * shared.NextDouble();
            nextBurst = now + 0.4 + Gap(shared, 0.28 * speedFactor * amountFactor);
        }

        Color Colour(int index) => Color.FromRgb((byte)palette[index * 3], (byte)palette[index * 3 + 1], (byte)palette[index * 3 + 2]);

        public GlitchMoment Moment(double now)
        {
            var flip = ((int)(now * 16) & 1) == 1;
            return new GlitchMoment
            {
                Flash = now < flashUntil ? Colour(flashColour) : (Color?)null,
                Dark = now >= flashUntil && now < flashGapUntil,
                Strobe = now < strobeUntil ? Colour(((int)((now - strobeStart) * strobeRate * 2) & 1) + 1) : (Color?)null,
                StrobeFrom = strobeFrom,
                StrobeTo = strobeTo,
                Tear = now < tearUntil ? Colour(flip ? 2 : 1) : (Color?)null,
                TearFrom = tearFrom,
                TearTo = tearTo,
                TearShift = flip ? -tearShift : tearShift
            };
        }

        static void Mix(ref double red, ref double green, ref double blue, float[] colours, int colour, double amount)
        {
            red += (colours[colour * 3] - red) * amount;
            green += (colours[colour * 3 + 1] - green) * amount;
            blue += (colours[colour * 3 + 2] - blue) * amount;
        }

        public void Render(double now, int leds, bool reverse)
        {
            var flashing = now < flashUntil;
            var dark = !flashing && now < flashGapUntil;
            var strobeColour = now < strobeUntil ? ((int)((now - strobeStart) * strobeRate * 2) & 1) + 1 : 0;
            var dropping = now < dropoutUntil;
            var bucket = (int)(now * 24);
            var streakWidth = Math.Max(0.04, 0.7 / leds);
            var ringWidth = Math.Max(0.05, 0.9 / leds);
            for (var led = 0; led < leds; led++)
            {
                var place = (led + 0.5) / leds;
                if (reverse) place = 1 - place;
                var shimmer = BaseLevel + 0.04 * Math.Sin(now * 1.3 + place * 4);
                double red = palette[0] * shimmer, green = palette[1] * shimmer, blue = palette[2] * shimmer;
                foreach (var streak in streaks)
                {
                    var age = now - streak.Born;
                    var behind = (streak.Start + streak.Velocity * age - place) * Math.Sign(streak.Velocity);
                    var width = streakWidth * streak.Spread;
                    if (behind < -4 * width || behind > 5 * streak.Tail) continue;
                    var fade = Math.Min(1, Math.Max(0, (streak.Life - age) / 0.3));
                    var strength = behind < 0 ? Math.Exp(-behind * behind / (width * width)) : Math.Exp(-behind / streak.Tail);
                    var echo = 0.5;
                    for (var ghost = 1; ghost <= 2; ghost++, echo *= 0.5)
                    {
                        var offset = behind - ghost * streak.Tail * 1.1;
                        strength = Math.Max(strength, echo * Math.Exp(-offset * offset / (width * width)));
                    }
                    Mix(ref red, ref green, ref blue, palette, streak.Colour, strength * fade);
                    Mix(ref red, ref green, ref blue, White, 0, 0.55 * fade * Math.Exp(-behind * behind / (0.25 * width * width)));
                }
                foreach (var ring in rings)
                {
                    var age = now - ring.Born;
                    var remaining = 1 - age / ring.Life;
                    var distance = Math.Abs(place - ring.Centre);
                    var outer = (distance - ring.Speed * age) / ringWidth;
                    var inner = (distance - ring.Speed * age * 0.55) / ringWidth;
                    Mix(ref red, ref green, ref blue, palette, ring.Colour, Math.Max(Math.Exp(-outer * outer), 0.45 * Math.Exp(-inner * inner)) * remaining * remaining);
                }
                if (strobeColour > 0 && place >= strobeFrom && place <= strobeTo) Mix(ref red, ref green, ref blue, palette, strobeColour, 0.95);
                if (flashing) Mix(ref red, ref green, ref blue, palette, flashColour, 0.9);
                if (dark || (dropping && (Hash(led, bucket) & 1023) < dropoutDensity * 1024))
                {
                    var keep = dark ? 0.12 : 0.06;
                    red *= keep;
                    green *= keep;
                    blue *= keep;
                }
                Output[led * 3] = (float)red;
                Output[led * 3 + 1] = (float)green;
                Output[led * 3 + 2] = (float)blue;
            }
            if (now < tearUntil && leds > 1) Tear(now, leds);
            for (var index = 0; index < leds * 3; index++) Output[index] = (float)(Output[index] * level);
        }

        void Tear(double now, int leds)
        {
            var from = (int)(tearFrom * leds);
            var to = Math.Min(leds, (int)Math.Ceiling(tearTo * leds));
            var shift = (int)Math.Round(tearShift * leds);
            if (shift == 0) shift = tearShift < 0 ? -1 : 1;
            if (((int)(now * 16) & 1) == 1) shift = -shift;
            var colour = ((int)(now * 16) & 1) + 1;
            Array.Copy(Output, scratch, leds * 3);
            for (var led = from; led < to; led++)
            {
                var source = Math.Max(0, Math.Min(leds - 1, led + shift)) * 3;
                double red = scratch[source];
                double green = scratch[source + 1];
                double blue = scratch[source + 2];
                Mix(ref red, ref green, ref blue, palette, colour, 0.6);
                Output[led * 3] = (float)red;
                Output[led * 3 + 1] = (float)green;
                Output[led * 3 + 2] = (float)blue;
            }
        }
    }

    sealed class GlitchLights : LightLoop
    {
        static readonly int[] FanEffects = { 26, 6, 22, 30 };
        readonly Random random = new Random();
        readonly Dictionary<OpenRgbDevice, GlitchField> fields = new Dictionary<OpenRgbDevice, GlitchField>();
        readonly LightingProfile profile;
        readonly GlitchField screen;
        double now;
        public volatile GlitchMoment Moment;

        public GlitchLights(OpenRgbClient client, string lighting, LightingProfile profile, Dictionary<string, DeviceWhite> whites, HashSet<string> ids)
            : base(client, lighting, profile, whites, "glitch", new HashSet<string>(LConnect.OpenRgbIds(lighting).Where(ids.Contains)), ids.Where(id => id == "HS2" || id.Contains(":")).ToList())
        {
            this.profile = profile;
            var seed = random.Next();
            foreach (var device in client.Devices)
                fields.Add(device, new GlitchField(profile.EffectOf(device.Setting), device.Palette, device.Zones.Max(), seed));
            var first = client.Devices.FirstOrDefault();
            if (first != null) screen = new GlitchField(profile.EffectOf(first.Setting), first.Palette, 1, seed);
            Begin();
        }

        protected override void Update(double now, double dt)
        {
            this.now = now;
            if (screen == null) return;
            screen.Advance(now);
            Moment = screen.Moment(now);
        }

        protected override void Paint(OpenRgbDevice device)
        {
            var field = fields[device];
            if (!field.Advance(now)) return;
            var at = 22;
            for (var zone = 0; zone < device.Zones.Count; zone++)
            {
                var leds = device.Zones[zone];
                field.Render(now, leds, device.Reverse[zone]);
                for (var led = 0; led < leds; led++, at += 4)
                {
                    var colour = Correct(device.Setting, WhiteCorrection.Correct(device.White, Color.FromRgb(Channel(field.Output[led * 3]), Channel(field.Output[led * 3 + 1]), Channel(field.Output[led * 3 + 2]))), device.Warmth[zone]);
                    device.Packet[at] = colour.R;
                    device.Packet[at + 1] = colour.G;
                    device.Packet[at + 2] = colour.B;
                }
            }
        }

        static byte Channel(float value) => (byte)Math.Min(255, Math.Max(0, value + 0.5f));

        protected override double Tolerance(Glow glow) => 0;

        protected override FanLook LookOf(Glow glow)
        {
            if (now - glow.At < (glow.Cooler ? 1.5 : 3.5) + glow.Extra) return null;
            glow.Extra = random.NextDouble() * (glow.Cooler ? 2 : 2.5);
            var setting = profile.EffectOf(glow.Setting);
            var effect = FanEffects[random.Next(FanEffects.Length)];
            while (effect == glow.Shown?.Effect) effect = FanEffects[random.Next(FanEffects.Length)];
            Color Tone(int index) => Gain(glow.Setting, WhiteCorrection.Correct(glow.White, glow.Palette[index]));
            Color Dim(Color colour) => Color.FromRgb((byte)(colour.R / 4), (byte)(colour.G / 4), (byte)(colour.B / 4));
            var colours = effect == 6 ? new[] { Tone(random.Next(3)) }
                : effect == 22 ? new[] { Tone(0), Tone(1) }
                : new[] { Dim(Tone(0)), Tone(1 + random.Next(2)) };
            return new FanLook(effect, Math.Max(1, Math.Min(5, setting.Speed + random.Next(-1, 3))), Math.Max(2, setting.Brightness), colours);
        }
    }

    sealed class GlitchSync
    {
        const double SettleSeconds = 2;
        readonly CaseLighting lighting;
        readonly Func<CaseSwitches> switches;
        readonly Func<bool> musicWanted;
        readonly DateTime startedAt = DateTime.UtcNow;
        LightingProfile profile;
        HashSet<string> ids = new HashSet<string>();
        GlitchLights lights;
        bool starting;
        string lastFailure;
        DateTime notBefore = DateTime.MinValue;

        public GlitchSync(CaseLighting lighting, Func<CaseSwitches> switches, Func<bool> musicWanted)
        {
            this.lighting = lighting;
            this.switches = switches;
            this.musicWanted = musicWanted;
            Load();
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            tick.Tick += (s, e) => Check();
            tick.Start();
        }

        void Load()
        {
            var active = LightingProfiles.Load().Active;
            profile = active;
            ids = new HashSet<string>(active == null ? new string[0] : active.Devices.Where(device => device.Included && LightingPayload.IsSoftware(active.EffectOf(device))).Select(device => device.Id));
        }

        public GlitchMoment Moment => lights?.Moment;

        public void Reload()
        {
            _ = Stop();
            Load();
            notBefore = DateTime.UtcNow.AddSeconds(SettleSeconds);
        }

        public void Check()
        {
            if (lights != null && lights.Failed) _ = Stop();
            var wanted = ids.Count > 0 && !switches().LightsOff && !lighting.Overriding && !musicWanted() && DateTime.UtcNow >= notBefore;
            if (wanted && lights == null && !starting) Start();
            else if (!wanted && lights != null) _ = Stop();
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

        async void Start()
        {
            starting = true;
            try
            {
                await lighting.Refresh();
                if (!await LConnect.Available()) return;
                if ((DateTime.UtcNow - startedAt).TotalMinutes < 3 && !await CaseLighting.DevicesReady(new HashSet<string>(ids.Where(id => id.All(char.IsDigit))))) return;
                var client = await Task.Run(() => new OpenRgbClient(ids));
                try
                {
                    var snapshot = CaseLighting.TakeSnapshot();
                    var whites = await LightingProfiles.WhitesAsync(profile);
                    lighting.Syncing = true;
                    lights = new GlitchLights(client, snapshot, profile, whites, ids);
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
                if (error.Message != lastFailure) Log.Write("glitch: " + error.Message);
                lastFailure = error.Message;
            }
            finally
            {
                starting = false;
            }
        }
    }
}
