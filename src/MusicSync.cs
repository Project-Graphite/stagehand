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
        public byte[] Packet;
        public double[] Glow;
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

        public bool Overwritten(OpenRgbDevice device)
        {
            Send(device.Index, RequestData, new byte[0]);
            var data = Receive(RequestData);
            var shown = data.Length - device.Packet.Length + 22;
            for (var at = 22; at < device.Packet.Length; at += 4)
                if (data[shown + at - 22] != device.Packet[at] || data[shown + at - 21] != device.Packet[at + 1] || data[shown + at - 20] != device.Packet[at + 2]) return true;
            return false;
        }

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
            device.Glow = new double[leds * 4];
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
        const double FrameSeconds = 0.033, TravelSeconds = 0.55, RefreshSeconds = 1.012, BackdropSeconds = 2;
        readonly OpenRgbClient client;
        readonly string lighting;
        readonly HashSet<string> openRgbIds, fanIds;
        readonly Func<string> mode;
        readonly Func<Color> accent;
        readonly bool fans;
        readonly Thread thread;
        readonly List<double[]> pulses = new List<double[]>();
        volatile bool stopping;
        double[] levels = new double[Bands];
        double bass, bassCeiling, envelope, loudness, loudCeiling, beat, peak, sinceBeat = 1;

        public MusicLights(OpenRgbClient client, string lighting, Func<string> mode, Func<Color> accent, bool fans)
        {
            this.client = client;
            this.lighting = lighting;
            this.mode = mode;
            this.accent = accent;
            this.fans = fans;
            openRgbIds = LConnect.OpenRgbIds(lighting);
            fanIds = new HashSet<string>(LConnect.DeviceIds(lighting).Except(openRgbIds));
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
            var last = 0.0;
            var frame = 0;
            double refreshAt = RefreshSeconds, refreshEvery = RefreshSeconds, burstAt = -1, burstBefore = -1, overwrittenAt = 0, backdropAt = -BackdropSeconds;
            Color? backdrop = null, fanTint = null;
            timeBeginPeriod(1);
            try
            {
                while (!stopping)
                {
                    var now = clock.Elapsed.TotalSeconds;
                    var dt = Math.Min(0.2, now - last);
                    last = now;
                    Listen(spectrum.Levels(dt), dt);
                    var style = mode();
                    var tint = accent();
                    var resting = style == "Spectrum" ? Colors.Black : Lit(tint, 0.1, 0);
                    if (resting != backdrop && now - backdropAt >= BackdropSeconds)
                    {
                        LConnect.Post(LConnect.SetLighting, LConnect.Solid(lighting, resting, fanIds)).GetAwaiter().GetResult();
                        if (fans && tint != fanTint)
                        {
                            LConnect.Post(LConnect.SetLighting, LConnect.Solid(lighting, Lit(tint, 0.85, 0), openRgbIds)).GetAwaiter().GetResult();
                            fanTint = tint;
                        }
                        backdrop = resting;
                        backdropAt = now;
                        refreshAt = clock.Elapsed.TotalSeconds + refreshEvery;
                        burstAt = burstBefore = -1;
                    }
                    foreach (var device in client.Devices)
                    {
                        if (device.Slow && (frame & 1) == 1) continue;
                        Paint(device, style, tint);
                        client.Show(device);
                    }
                    frame++;
                    for (var time = clock.Elapsed.TotalSeconds; time < now + FrameSeconds && !stopping; time = clock.Elapsed.TotalSeconds)
                    {
                        if (time < refreshAt - 0.04)
                        {
                            Thread.Sleep(Math.Max(1, (int)((Math.Min(now + FrameSeconds, refreshAt - 0.04) - time) * 1000)));
                            continue;
                        }
                        var overwritten = false;
                        foreach (var device in client.Devices)
                        {
                            if (!client.Overwritten(device)) continue;
                            client.Show(device);
                            overwritten = true;
                        }
                        if (overwritten)
                        {
                            if (burstAt < 0) burstAt = time;
                            overwrittenAt = time;
                        }
                        else if (burstAt >= 0 && time - overwrittenAt > 0.08)
                        {
                            if (burstBefore >= 0 && burstAt - burstBefore > 0.8 && burstAt - burstBefore < 1.3) refreshEvery = burstAt - burstBefore;
                            refreshAt = burstAt + refreshEvery;
                            burstBefore = burstAt;
                            burstAt = -1;
                        }
                        else if (burstAt < 0 && time > refreshAt + 0.2)
                        {
                            refreshAt += refreshEvery;
                            burstBefore = -1;
                        }
                        Thread.SpinWait(200);
                    }
                }
                foreach (var device in client.Devices)
                {
                    Array.Clear(device.Packet, 22, device.Packet.Length - 22);
                    client.Show(device);
                }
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

        void Listen(double[] next, double dt)
        {
            levels = next;
            var heard = (next[0] + next[1] + next[2] + next[3]) / 4;
            bassCeiling = Math.Max(heard, bassCeiling - dt * 0.03);
            var low = heard / Math.Max(0.12, bassCeiling);
            var rise = low - bass;
            bass = low;
            sinceBeat += dt;
            if (rise > 0.12 && low > 0.5 && sinceBeat > 0.18)
            {
                beat = 1;
                sinceBeat = 0;
                pulses.Add(new[] { 0.0, 0.55 + 0.45 * low });
            }
            beat *= Math.Exp(-dt * 7);
            envelope += (low - envelope) * (low > envelope ? 0.5 : 1 - Math.Exp(-dt * 5));
            var volume = next.Average();
            loudCeiling = Math.Max(volume, loudCeiling - dt * 0.03);
            loudness += (volume / Math.Max(0.15, loudCeiling) - loudness) * (1 - Math.Exp(-dt * 12));
            peak = Math.Max(loudness, peak - dt * 0.45);
            foreach (var pulse in pulses) pulse[0] += dt / TravelSeconds;
            pulses.RemoveAll(pulse => pulse[0] > 1.3);
        }

        void Paint(OpenRgbDevice device, string style, Color tint)
        {
            var at = 22;
            foreach (var leds in device.Zones)
                for (var led = 0; led < leds; led++, at += 4)
                {
                    var colour = leds == 1 ? Pulse(tint) : Colour(style, tint, (led + 0.5) / leds, leds);
                    device.Packet[at] = Ease(device.Glow, at - 22, colour.R);
                    device.Packet[at + 1] = Ease(device.Glow, at - 21, colour.G);
                    device.Packet[at + 2] = Ease(device.Glow, at - 20, colour.B);
                }
        }

        static byte Ease(double[] glow, int index, byte wanted)
        {
            glow[index] += (wanted - glow[index]) * (wanted > glow[index] ? 0.7 : 0.22);
            return (byte)Math.Round(glow[index]);
        }

        Color Colour(string style, Color tint, double place, int leds)
        {
            if (style == "Pulse") return Pulse(tint);
            if (style == "Wave")
            {
                var glow = 0.5 * envelope * Math.Exp(-place * place / 0.03);
                foreach (var pulse in pulses) glow += pulse[1] * Math.Exp(-(place - pulse[0]) * (place - pulse[0]) / 0.012);
                return Lit(tint, 0.05 + 0.95 * Math.Min(1, glow), Math.Max(0, glow - 0.75));
            }
            if (style == "Meter")
            {
                var fill = Math.Pow(loudness, 0.8);
                if (Math.Abs(place - Math.Pow(peak, 0.8)) < 0.6 / leds) return Lit(tint, 1, 0.8);
                return place <= fill ? Lit(tint, 0.35 + 0.65 * place, 0) : Lit(tint, 0.03, 0);
            }
            var level = levels[Math.Min(Bands - 1, (int)(place * Bands))];
            return Hue(place * 280, 0.02 + 0.98 * Math.Pow(level, 1.6));
        }

        Color Pulse(Color tint) => Lit(tint, 0.1 + 0.9 * Math.Pow(envelope, 1.5), 0.2 * beat);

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
