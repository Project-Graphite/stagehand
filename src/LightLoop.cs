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

namespace Stagehand
{
    sealed class OpenRgbDevice
    {
        public uint Index;
        public int Type;
        public bool Slow;
        public List<int> Zones = new List<int>();
        public List<int> Warmth = new List<int>();
        public List<bool> Reverse = new List<bool>();
        public DeviceLighting Setting;
        public DeviceWhite White;
        public Color[] Palette;
        public byte[] Packet;
        byte[] sent;
        double sentAt;

        public bool Due(double now)
        {
            if (sent != null && now - sentAt < 1 && Same()) return false;
            sent = sent ?? new byte[Packet.Length];
            Buffer.BlockCopy(Packet, 0, sent, 0, Packet.Length);
            sentAt = now;
            return true;
        }

        bool Same()
        {
            for (var index = 0; index < Packet.Length; index++)
                if (Packet[index] != sent[index]) return false;
            return true;
        }
    }

    sealed class OpenRgbClient : IDisposable
    {
        const uint RequestCount = 0, RequestData = 1, SetClientName = 50, UpdateLeds = 1050, SetCustomMode = 1100;
        const int Dram = 1, Gpu = 2;
        readonly TcpClient tcp = new TcpClient { NoDelay = true };
        readonly NetworkStream stream;
        public readonly List<OpenRgbDevice> Devices = new List<OpenRgbDevice>();

        public OpenRgbClient(HashSet<string> only = null)
        {
            tcp.Connect("127.0.0.1", 6742);
            stream = tcp.GetStream();
            stream.ReadTimeout = stream.WriteTimeout = 2000;
            Send(0, SetClientName, Encoding.ASCII.GetBytes("Stagehand\0"));
            Send(0, RequestCount, new byte[0]);
            var count = BitConverter.ToUInt32(Receive(RequestCount), 0);
            for (uint index = 0; index < count; index++)
            {
                if (only != null && !only.Contains(index.ToString())) continue;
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

        internal static byte[] Header(uint device, uint id, int size)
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

        internal static OpenRgbDevice Parse(uint index, byte[] data)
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
            var device = new OpenRgbDevice { Index = index, Type = type, Slow = type == Dram || type == Gpu };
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

    sealed class WhiteBalance
    {
        readonly byte red, green, blue;

        public WhiteBalance(DeviceLighting setting, int warmth)
        {
            var white = LightLoop.Correct(setting, Colors.White, warmth);
            red = white.R;
            green = white.G;
            blue = white.B;
        }

        public Color Apply(Color colour)
        {
            var peak = Math.Max(colour.R, Math.Max(colour.G, colour.B));
            if (peak == 0) return colour;
            double scaledRed = colour.R * red, scaledGreen = colour.G * green, scaledBlue = colour.B * blue;
            var balanced = Math.Max(scaledRed, Math.Max(scaledGreen, scaledBlue));
            if (balanced == 0) return Colors.Black;
            byte Scale(double value) => (byte)Math.Round(value * peak / balanced);
            return Color.FromRgb(Scale(scaledRed), Scale(scaledGreen), Scale(scaledBlue));
        }
    }

    abstract class LightLoop
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr CreateWaitableTimerEx(IntPtr attributes, string name, uint flags, uint access);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr timer, ref long dueTime, int period, IntPtr completion, IntPtr argument, bool resume);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

        const double FrameSeconds = 1.0 / 60;
        readonly OpenRgbClient client;
        readonly string lighting;
        readonly HashSet<string> held;
        readonly string label;
        readonly List<Glow> glows = new List<Glow>();
        readonly List<KeyValuePair<Glow, FanLook>> due = new List<KeyValuePair<Glow, FanLook>>();
        readonly Thread thread;
        readonly TaskCompletionSource<bool> finished = new TaskCompletionSource<bool>();
        volatile bool stopping;
        Task posting = Task.CompletedTask;

        protected sealed class Glow
        {
            public readonly string Id;
            public readonly bool Cooler;
            public readonly DeviceLighting Setting;
            public readonly DeviceWhite White;
            public readonly Color[] Palette;
            public double At = -100, Extra = 0;
            public FanLook Shown;

            public Glow(string id, DeviceLighting setting, DeviceWhite white, Color[] palette)
            {
                Id = id;
                Cooler = id == "HS2";
                Setting = setting;
                White = white;
                Palette = palette;
            }
        }

        protected LightLoop(OpenRgbClient client, string lighting, LightingProfile profile, Dictionary<string, DeviceWhite> whites, string label, HashSet<string> held, IEnumerable<string> fanIds)
        {
            this.client = client;
            this.lighting = lighting;
            this.label = label;
            this.held = held;
            DeviceLighting SettingOf(string id) => profile?.Devices.FirstOrDefault(device => device.Id == id);
            Color[] PaletteOf(DeviceLighting setting)
            {
                var colours = setting == null ? null : profile.EffectOf(setting).Colors;
                return colours == null || colours.Count == 0 ? null : colours.Select(colour => (Color)ColorConverter.ConvertFromString(colour)).ToArray();
            }
            DeviceWhite WhiteOf(string id) => whites.TryGetValue(id, out var white) ? white : null;
            foreach (var id in fanIds) glows.Add(new Glow(id, SettingOf(id), WhiteOf(id), PaletteOf(SettingOf(id))));
            var zone = 0;
            foreach (var device in client.Devices)
            {
                device.Setting = SettingOf(device.Index.ToString());
                device.White = WhiteOf(device.Index.ToString());
                device.Palette = PaletteOf(device.Setting);
                foreach (var leds in device.Zones)
                {
                    device.Warmth.Add(LConnect.DeviceSetting(lighting, "ColorTempList", zone.ToString()));
                    device.Reverse.Add(LConnect.DeviceSetting(lighting, "DirectionList", zone++.ToString()) == 1);
                }
            }
            thread = new Thread(Run) { IsBackground = true, Name = label + " lights" };
        }

        public bool Failed { get; private set; }

        public Task Stop()
        {
            stopping = true;
            return Task.WhenAny(finished.Task, Task.Delay(12000));
        }

        protected void Begin() => thread.Start();

        protected virtual void Open()
        {
        }

        protected virtual void Close()
        {
        }

        protected abstract void Update(double now, double dt);

        protected abstract void Paint(OpenRgbDevice device);

        protected virtual void BeginAmbient()
        {
        }

        protected abstract double Tolerance(Glow glow);

        protected abstract FanLook LookOf(Glow glow);

        protected void ForgetLooks()
        {
            foreach (var glow in glows) glow.Shown = null;
        }

        void Run()
        {
            Open();
            var clock = Stopwatch.StartNew();
            double last = 0, next = 0;
            var frame = 0;
            var timer = CreateWaitableTimerEx(IntPtr.Zero, null, 0x2, 0x1F0003);
            try
            {
                LConnect.Post(LConnect.SetLighting, LConnect.Hold(lighting, held)).GetAwaiter().GetResult();
                while (!stopping)
                {
                    var now = clock.Elapsed.TotalSeconds;
                    var dt = Math.Min(0.1, now - last);
                    last = now;
                    Update(now, dt);
                    foreach (var device in client.Devices)
                    {
                        if (device.Slow && (frame & 1) == 1) continue;
                        Paint(device);
                        if (device.Due(now)) client.Show(device);
                    }
                    frame++;
                    Ambient(now);
                    next = Math.Max(next + FrameSeconds, clock.Elapsed.TotalSeconds - FrameSeconds);
                    var wait = next - clock.Elapsed.TotalSeconds;
                    if (wait > 0)
                    {
                        var due = -(long)(wait * 10000000);
                        SetWaitableTimer(timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, false);
                        WaitForSingleObject(timer, uint.MaxValue);
                    }
                }
                foreach (var device in client.Devices)
                {
                    Array.Clear(device.Packet, 22, device.Packet.Length - 22);
                    client.Show(device);
                }
                posting.GetAwaiter().GetResult();
                LConnect.Post(LConnect.SetLighting, LConnect.Solid(lighting, Colors.Black, new HashSet<string>(LConnect.DeviceIds(lighting).Except(held)))).GetAwaiter().GetResult();
            }
            catch (Exception error)
            {
                Log.Write(label + " sync: " + error);
                Failed = true;
            }
            finally
            {
                CloseHandle(timer);
                Close();
                client.Dispose();
                finished.SetResult(true);
            }
        }

        void Ambient(double now)
        {
            if (!posting.IsCompleted) return;
            posting.GetAwaiter().GetResult();
            BeginAmbient();
            due.Clear();
            foreach (var glow in glows)
            {
                var look = LookOf(glow);
                if (look != null && (glow.Shown == null || !look.Near(glow.Shown, Tolerance(glow)))) due.Add(new KeyValuePair<Glow, FanLook>(glow, look));
            }
            if (due.Count == 0) return;
            foreach (var item in due)
            {
                item.Key.At = now;
                item.Key.Shown = item.Value;
            }
            posting = Post(due.ToList());
        }

        async Task Post(List<KeyValuePair<Glow, FanLook>> looks)
        {
            while (looks.Count > 0)
            {
                var first = looks[0].Value;
                var group = looks.Where(item => item.Value.Near(first, 1 / 255.0)).ToList();
                looks.RemoveAll(group.Contains);
                await LConnect.Post(LConnect.SetLighting, LConnect.Look(lighting, first, new HashSet<string>(group.Select(item => item.Key.Id))));
            }
        }

        protected static Color Gain(DeviceLighting setting, Color colour) => setting == null || !LightingPayload.HasGains(setting) ? colour : LightingPayload.Adjust(colour, setting);

        public static Color Correct(DeviceLighting setting, Color colour, int warmth)
        {
            var peak = Math.Max(colour.R, Math.Max(colour.G, colour.B));
            if (peak == 0) return colour;
            var scale = peak / 255.0;
            byte Up(byte value) => (byte)Math.Min(255, Math.Round(value / scale));
            byte Down(byte value) => (byte)Math.Round(value * scale);
            var corrected = Warm(Gain(setting, Color.FromRgb(Up(colour.R), Up(colour.G), Up(colour.B))), warmth);
            return Color.FromRgb(Down(corrected.R), Down(corrected.G), Down(corrected.B));
        }

        public static Color CorrectWhite(DeviceLighting setting, Color colour, int warmth) => new WhiteBalance(setting, warmth).Apply(colour);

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
    }
}
