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
    sealed class OpenRgbDevice
    {
        public uint Index;
        public bool Slow;
        public List<int> Zones = new List<int>();
        public List<int> Warmth = new List<int>();
        public List<bool> Reverse = new List<bool>();
        public DeviceLighting Setting;
        public Color[] Palette;
        public byte[] Packet;
    }

    sealed class OpenRgbClient : IDisposable
    {
        const uint RequestCount = 0, RequestData = 1, SetClientName = 50, UpdateLeds = 1050, SetCustomMode = 1100;
        const int Dram = 1, Gpu = 2;
        readonly TcpClient tcp = new TcpClient { NoDelay = true };
        readonly NetworkStream stream;
        public readonly List<OpenRgbDevice> Devices = new List<OpenRgbDevice>();

        public OpenRgbClient()
        {
            tcp.Connect("127.0.0.1", 6742);
            stream = tcp.GetStream();
            stream.ReadTimeout = stream.WriteTimeout = 2000;
            Send(0, SetClientName, Encoding.ASCII.GetBytes("Stagehand\0"));
            Send(0, RequestCount, new byte[0]);
            var count = BitConverter.ToUInt32(Receive(RequestCount), 0);
            for (uint index = 0; index < count; index++)
            {
                Send(index, RequestData, new byte[0]);
                var device = Parse(index, Receive(RequestData));
                if (device.Zones.Sum() == 0) continue;
                Send(index, SetCustomMode, new byte[0]);
                Devices.Add(device);
            }
        }

        public void Dispose() => tcp.Close();

        public void Show(OpenRgbDevice device) => stream.Write(device.Packet, 0, device.Packet.Length);

        void Send(uint device, uint id, byte[] data)
        {
            var packet = Header(device, id, data.Length);
            data.CopyTo(packet, 16);
            stream.Write(packet, 0, packet.Length);
        }

        static byte[] Header(uint device, uint id, int size)
        {
            var packet = new byte[16 + size];
            Encoding.ASCII.GetBytes("ORGB").CopyTo(packet, 0);
            BitConverter.GetBytes(device).CopyTo(packet, 4);
            BitConverter.GetBytes(id).CopyTo(packet, 8);
            BitConverter.GetBytes((uint)size).CopyTo(packet, 12);
            return packet;
        }

        byte[] Receive(uint id)
        {
            while (true)
            {
                var header = Read(16);
                var data = Read((int)BitConverter.ToUInt32(header, 12));
                if (BitConverter.ToUInt32(header, 8) == id) return data;
            }
        }

        byte[] Read(int size)
        {
            var bytes = new byte[size];
            for (var read = 0; read < size;)
            {
                var got = stream.Read(bytes, read, size - read);
                if (got == 0) throw new IOException("OpenRGB closed the connection");
                read += got;
            }
            return bytes;
        }

        static OpenRgbDevice Parse(uint index, byte[] data)
        {
            var at = 4;
            int Int() { at += 4; return BitConverter.ToInt32(data, at - 4); }
            int Short() { at += 2; return BitConverter.ToUInt16(data, at - 2); }
            void Skip(int width)
            {
                var count = Short();
                at += count * width;
            }

            var type = Int();
            for (var text = 0; text < 5; text++) Skip(1);
            var modes = Short();
            at += 4;
            for (var mode = 0; mode < modes; mode++)
            {
                Skip(1);
                at += 36;
                Skip(4);
            }
            var device = new OpenRgbDevice { Index = index, Slow = type == Dram || type == Gpu };
            var zones = Short();
            for (var zone = 0; zone < zones; zone++)
            {
                Skip(1);
                at += 12;
                device.Zones.Add(Int());
                Skip(1);
            }
            var leds = device.Zones.Sum();
            device.Packet = Header(index, UpdateLeds, 6 + leds * 4);
            BitConverter.GetBytes((uint)(6 + leds * 4)).CopyTo(device.Packet, 16);
            BitConverter.GetBytes((ushort)leds).CopyTo(device.Packet, 20);
            return device;
        }
    }

    sealed class MusicLights
    {
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint milliseconds);
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern uint timeEndPeriod(uint milliseconds);

        const int Bands = 32;
        const double FrameSeconds = 1.0 / 60, TravelSeconds = 0.55;
        readonly OpenRgbClient client;
        readonly Settings settings;
        readonly string lighting;
        readonly HashSet<string> openRgbIds;
        readonly Func<string> mode;
        readonly Func<Color> accent;
        readonly List<Glow> glows = new List<Glow>();
        readonly List<KeyValuePair<Glow, FanLook>> due = new List<KeyValuePair<Glow, FanLook>>();
        readonly Thread thread;
        readonly List<double[]> pulses = new List<double[]>();
        readonly MusicAnalysis analysis = new MusicAnalysis(Bands);
        readonly MusicEnergy energy = new MusicEnergy();
        static readonly int[] AutoEffects = { 4, 11, 6, 21 }, AutoSpeeds = { 1, 2, 4, 5 };
        volatile bool stopping;
        Task posting = Task.CompletedTask;
        double peak, fanLevel, cycle;
        bool fromProfile, classic;
        string fanStyle;

        sealed class Glow
        {
            public readonly string Id;
            public readonly bool Cooler;
            public readonly DeviceLighting Setting;
            public readonly Color[] Palette;
            public double At = -100, Looked = -100;
            public FanLook Shown;

            public Glow(string id, DeviceLighting setting, Color[] palette)
            {
                Id = id;
                Cooler = id == "HS2";
                Setting = setting;
                Palette = palette;
            }
        }

        public MusicLights(OpenRgbClient client, Settings settings, string lighting, Func<string> mode, Func<Color> accent, bool withFans)
        {
            this.client = client;
            this.settings = settings;
            this.lighting = lighting;
            this.mode = mode;
            this.accent = accent;
            openRgbIds = LConnect.OpenRgbIds(lighting);
            var profile = LightingProfiles.Load().Active;
            DeviceLighting SettingOf(string id) => profile?.Devices.FirstOrDefault(device => device.Id == id);
            Color[] PaletteOf(DeviceLighting setting)
            {
                var colours = setting == null ? null : (profile.Together ? profile.All : setting.Effect).Colors;
                return colours == null || colours.Count == 0 ? null : colours.Select(colour => (Color)ColorConverter.ConvertFromString(colour)).ToArray();
            }
            var everything = LConnect.DeviceIds(lighting).ToList();
            if (withFans)
                foreach (var id in everything.Where(id => id == "HS2" || id.Contains(":")))
                    glows.Add(new Glow(id, SettingOf(id), PaletteOf(SettingOf(id))));
            var zone = 0;
            foreach (var device in client.Devices)
            {
                device.Setting = SettingOf(device.Index.ToString());
                device.Palette = PaletteOf(device.Setting);
                foreach (var leds in device.Zones)
                {
                    device.Warmth.Add(LConnect.DeviceSetting(lighting, "ColorTempList", zone.ToString()));
                    device.Reverse.Add(LConnect.DeviceSetting(lighting, "DirectionList", zone++.ToString()) == 1);
                }
            }
            thread = new Thread(Run) { IsBackground = true, Name = "music lights" };
            thread.Start();
        }

        public bool Failed { get; private set; }

        public void Stop()
        {
            stopping = true;
            thread.Join(12000);
        }

        void Run()
        {
            var spectrum = new AudioSpectrum(Bands);
            var clock = Stopwatch.StartNew();
            double last = 0, next = 0;
            var frame = 0;
            timeBeginPeriod(1);
            try
            {
                LConnect.Post(LConnect.SetLighting, LConnect.Hold(lighting, openRgbIds)).GetAwaiter().GetResult();
                while (!stopping)
                {
                    var now = clock.Elapsed.TotalSeconds;
                    var dt = Math.Min(0.1, now - last);
                    last = now;
                    spectrum.Update();
                    Listen(spectrum.Decibels, dt);
                    cycle = (cycle + dt * 40) % 360;
                    var style = mode();
                    var source = settings.MusicSyncColor;
                    fromProfile = source == "Profile";
                    classic = source == "Default" || source == "Rainbow";
                    var tint = source == "Rainbow" ? Hue(cycle, 1) : accent();
                    foreach (var device in client.Devices)
                    {
                        if (device.Slow && (frame & 1) == 1) continue;
                        Paint(device, style, tint);
                        client.Show(device);
                    }
                    frame++;
                    Ambient(now, tint);
                    next = Math.Max(next + FrameSeconds, clock.Elapsed.TotalSeconds - FrameSeconds);
                    var wait = next - clock.Elapsed.TotalSeconds;
                    if (wait > 0) Thread.Sleep((int)(wait * 1000));
                }
                foreach (var device in client.Devices)
                {
                    Array.Clear(device.Packet, 22, device.Packet.Length - 22);
                    client.Show(device);
                }
                posting.GetAwaiter().GetResult();
                LConnect.Post(LConnect.SetLighting, LConnect.Solid(lighting, Colors.Black, new HashSet<string>(LConnect.DeviceIds(lighting).Except(openRgbIds)))).GetAwaiter().GetResult();
            }
            catch (Exception error) when (error is IOException || error is HttpRequestException || error is TaskCanceledException)
            {
                Log.Write("music sync: " + error.Message);
                Failed = true;
            }
            finally
            {
                timeEndPeriod(1);
                spectrum.Stop();
                client.Dispose();
            }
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
            fanLevel += (analysis.Loudness - fanLevel) * (1 - Math.Exp(-dt * 3));
            energy.Update(analysis, dt);
        }

        void Ambient(double now, Color tint)
        {
            if (!posting.IsCompleted) return;
            posting.GetAwaiter().GetResult();
            var animated = settings.MusicSyncFanStyle == "Animated";
            if (settings.MusicSyncFanStyle != fanStyle)
            {
                fanStyle = settings.MusicSyncFanStyle;
                foreach (var glow in glows) glow.Shown = null;
            }
            due.Clear();
            foreach (var glow in glows)
            {
                if (now - glow.At < (animated ? glow.Cooler ? 1.5 : 3.5 : glow.Cooler ? 0.5 : 1) || now - glow.Looked < 0.2) continue;
                glow.Looked = now;
                var look = animated ? AnimatedLook(glow, tint) : BrightnessLook(glow, tint);
                if (glow.Shown == null || !look.Near(glow.Shown, animated ? 0.12 : glow.Cooler ? 0.15 : 0.08)) due.Add(new KeyValuePair<Glow, FanLook>(glow, look));
            }
            if (due.Count == 0) return;
            var first = due[0].Value;
            var group = due.Where(item => item.Value.Near(first, 1 / 255.0)).ToList();
            posting = LConnect.Post(LConnect.SetLighting, LConnect.Look(lighting, first, new HashSet<string>(group.Select(item => item.Key.Id))));
            foreach (var item in group)
            {
                item.Key.At = now;
                item.Key.Shown = item.Value;
            }
        }

        FanLook BrightnessLook(Glow glow, Color tint)
        {
            var level = glow.Cooler ? Math.Pow(analysis.Loudness, 1.3) : 0.12 + 0.88 * fanLevel;
            return new FanLook(3, 0, 0, new[] { Cap(Lit(GlowTint(glow, tint), level * settings.MusicSyncFanIntensity, 0)) });
        }

        FanLook AnimatedLook(Glow glow, Color tint)
        {
            var follow = glow.Cooler ? energy.Follow : energy.Level;
            var section = energy.Drop ? 3 : glow.Cooler ? Math.Min(3, (int)(follow * 4)) : energy.Bucket;
            var info = LightingEffects.All.FirstOrDefault(effect => effect.Id == settings.MusicSyncFanEffect) ?? LightingEffects.Find(AutoEffects[section]);
            var strength = Math.Min(1, settings.MusicSyncFanIntensity * (energy.Drop ? 1 : 0.3 + 0.7 * follow)) * settings.MusicSyncBrightness;
            return new FanLook(info.Id, info.Speed ? AutoSpeeds[section] : 3, Math.Max(2, Math.Min(5, (int)Math.Round(1 + 4 * strength))), MusicColours.Palette(GlowTint(glow, tint), info.Colors.Length));
        }

        Color GlowTint(Glow glow, Color tint) => Gain(glow.Setting, fromProfile && glow.Palette != null ? glow.Palette[0] : tint);

        static Color Gain(DeviceLighting setting, Color colour) => setting == null || !LightingPayload.HasGains(setting) ? colour : LightingPayload.Adjust(colour, setting);

        void Paint(OpenRgbDevice device, string style, Color tint)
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
                    var colour = Cap(Warm(Gain(device.Setting, leds == 1 ? Pulse(shade) : Colour(style, shade, place, leds)), device.Warmth[zone]));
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

        static Color Warm(Color colour, int warmth)
        {
            if (warmth == 0 || colour.R + colour.G + colour.B == 0) return colour;
            var strength = Math.Abs(warmth) / 100.0;
            var offset = 0.1 * strength * Math.Min(1, Math.Max(colour.R, Math.Max(colour.G, colour.B)) / 32.0);
            byte Shift(byte value, double scale) => (byte)Math.Round(Math.Max(0, Math.Min(1, (offset + value / 255.0) * scale)) * 255);
            return warmth < 0
                ? Color.FromRgb(Shift(colour.R, 1 - 0.8 * strength), Shift(colour.G, 1 - 0.2 * strength), Shift(colour.B, 1 + 0.9 * strength))
                : Color.FromRgb(Shift(colour.R, 1 + 0.9 * strength), Shift(colour.G, 1 + 0.15 * strength), Shift(colour.B, 1 - 0.8 * strength));
        }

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
        MusicLights lights;
        bool starting, withFans;
        string lastFailure;
        DateTime playedAt = DateTime.MinValue;

        public MusicSync(Settings settings, LyricsWindow window, CaseLighting lighting, Func<CaseSwitches> switches)
        {
            this.settings = settings;
            this.window = window;
            this.lighting = lighting;
            this.switches = switches;
            settings.Changed += Check;
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            tick.Tick += (s, e) => Check();
            tick.Start();
        }

        public void Check()
        {
            if (window.Player.IsPlaying) playedAt = DateTime.UtcNow;
            if (lights != null && (lights.Failed || withFans != settings.MusicSyncFans)) Stop();
            var wanted = settings.MusicSync && !switches().LightsOff && !lighting.Overriding && (DateTime.UtcNow - playedAt).TotalSeconds < 4;
            if (wanted && lights == null && !starting) Start();
            else if (!wanted && lights != null) Stop();
        }

        public void Stop()
        {
            if (lights == null) return;
            lights.Stop();
            lights = null;
            lighting.Syncing = false;
            lighting.Reapply();
        }

        async void Start()
        {
            starting = true;
            try
            {
                await lighting.Refresh();
                if (!await LConnect.Available()) return;
                var client = await Task.Run(() => new OpenRgbClient());
                try
                {
                    var snapshot = CaseLighting.TakeSnapshot();
                    withFans = settings.MusicSyncFans;
                    lighting.Syncing = true;
                    lights = new MusicLights(client, settings, snapshot, () => settings.MusicSyncMode, () => settings.MusicSyncColor == "Cover" || settings.MusicSyncColor == "Profile" ? window.CoverAccent : Graphite.ParseColor(settings.MusicSyncColor, window.SceneAccent), withFans);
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
