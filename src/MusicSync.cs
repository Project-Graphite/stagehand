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
        readonly string lighting;
        readonly HashSet<string> openRgbIds;
        readonly Func<string> mode;
        readonly Func<Color> accent;
        readonly List<Glow> glows = new List<Glow>();
        readonly Thread thread;
        readonly List<double[]> pulses = new List<double[]>();
        readonly MusicAnalysis analysis = new MusicAnalysis(Bands);
        volatile bool stopping;
        Task posting = Task.CompletedTask;
        double peak, fanLevel;

        sealed class Glow
        {
            public readonly HashSet<string> Skip;
            public readonly double Every, Step;
            public readonly Func<double> Level;
            public double At = -1;
            public Color? Shown;

            public Glow(HashSet<string> skip, double every, double step, Func<double> level)
            {
                Skip = skip;
                Every = every;
                Step = step;
                Level = level;
            }
        }

        public MusicLights(OpenRgbClient client, string lighting, Func<string> mode, Func<Color> accent, bool withFans)
        {
            this.client = client;
            this.lighting = lighting;
            this.mode = mode;
            this.accent = accent;
            openRgbIds = LConnect.OpenRgbIds(lighting);
            var everything = LConnect.DeviceIds(lighting).ToList();
            if (withFans && everything.Contains("HS2")) glows.Add(new Glow(new HashSet<string>(everything.Where(id => id != "HS2")), 0.5, 0.15, () => Math.Pow(analysis.Loudness, 1.3)));
            if (withFans && everything.Any(id => id.Contains(":"))) glows.Add(new Glow(new HashSet<string>(everything.Where(id => !id.Contains(":"))), 1, 0.18, () => 0.12 + 0.88 * fanLevel));
            var zone = 0;
            foreach (var device in client.Devices)
                foreach (var leds in device.Zones)
                {
                    device.Warmth.Add(LConnect.DeviceSetting(lighting, "ColorTempList", zone.ToString()));
                    device.Reverse.Add(LConnect.DeviceSetting(lighting, "DirectionList", zone++.ToString()) == 1);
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
                    var style = mode();
                    var tint = accent();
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
            analysis.Update(decibels, dt);
            if (analysis.Onset > 0) pulses.Add(new[] { 0.0, 0.55 + 0.45 * analysis.Onset });
            foreach (var pulse in pulses) pulse[0] += dt / TravelSeconds;
            pulses.RemoveAll(pulse => pulse[0] > 1.3);
            peak = Math.Max(analysis.Loudness, peak - dt * 0.45);
            fanLevel += (analysis.Loudness - fanLevel) * (1 - Math.Exp(-dt));
        }

        void Ambient(double now, Color tint)
        {
            if (!posting.IsCompleted) return;
            posting.GetAwaiter().GetResult();
            foreach (var glow in glows)
            {
                var wanted = Lit(tint, glow.Level(), 0);
                if (now - glow.At < glow.Every || glow.Shown is Color shown && Math.Max(Math.Abs(wanted.R - shown.R), Math.Max(Math.Abs(wanted.G - shown.G), Math.Abs(wanted.B - shown.B))) < glow.Step * 255) continue;
                posting = LConnect.Post(LConnect.SetLighting, LConnect.Solid(lighting, wanted, glow.Skip));
                glow.At = now;
                glow.Shown = wanted;
                return;
            }
        }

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
                    var colour = Warm(leds == 1 ? Pulse(tint) : Colour(style, tint, place, leds), device.Warmth[zone]);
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
            return Hue(place * 280, 0.02 + 0.98 * level * level);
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
                    lights = new MusicLights(client, snapshot, () => settings.MusicSyncMode, () => window.CoverAccent, withFans);
                    lastFailure = null;
                }
                catch
                {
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
