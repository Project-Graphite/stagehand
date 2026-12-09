using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Stagehand
{
    enum AmbientEdge { Left, Right, Top, Bottom, Screen }

    struct AmbientCrop
    {
        public int X, Y, Width, Height;

        public static readonly AmbientCrop Full = new AmbientCrop { X = 0, Y = 0, Width = AmbientZones.Columns, Height = AmbientZones.Rows };

        public bool Same(AmbientCrop other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;

        public bool Covers(AmbientCrop other) => X <= other.X && Y <= other.Y && X + Width >= other.X + other.Width && Y + Height >= other.Y + other.Height;
    }

    static class AmbientZones
    {
        public const int Columns = 64, Rows = 36;
        const double SideDepth = 0.2, EdgeDepth = 0.25;

        public static AmbientEdge EdgeOf(int deviceType)
        {
            switch (deviceType)
            {
                case 0: return AmbientEdge.Left;
                case 1: return AmbientEdge.Right;
                case 2: return AmbientEdge.Bottom;
                case 4: return AmbientEdge.Top;
                default: return AmbientEdge.Screen;
            }
        }

        public static void Average(byte[] bgra, AmbientCrop crop, AmbientEdge edge, double from, double to, float[] rgb, int at)
        {
            int x0 = crop.X, x1 = crop.X + crop.Width, y0 = crop.Y, y1 = crop.Y + crop.Height;
            switch (edge)
            {
                case AmbientEdge.Left:
                    x1 = x0 + Math.Max(1, (int)Math.Round(crop.Width * SideDepth));
                    Span(ref y0, ref y1, from, to);
                    break;
                case AmbientEdge.Right:
                    x0 = x1 - Math.Max(1, (int)Math.Round(crop.Width * SideDepth));
                    Span(ref y0, ref y1, from, to);
                    break;
                case AmbientEdge.Top:
                    y1 = y0 + Math.Max(1, (int)Math.Round(crop.Height * EdgeDepth));
                    Span(ref x0, ref x1, from, to);
                    break;
                case AmbientEdge.Bottom:
                    y0 = y1 - Math.Max(1, (int)Math.Round(crop.Height * EdgeDepth));
                    Span(ref x0, ref x1, from, to);
                    break;
            }
            long red = 0, green = 0, blue = 0;
            for (var y = y0; y < y1; y++)
                for (var x = x0; x < x1; x++)
                {
                    var index = (y * Columns + x) * 4;
                    blue += bgra[index];
                    green += bgra[index + 1];
                    red += bgra[index + 2];
                }
            var count = (double)((y1 - y0) * (x1 - x0));
            rgb[at] = (float)(red / count);
            rgb[at + 1] = (float)(green / count);
            rgb[at + 2] = (float)(blue / count);
        }

        static void Span(ref int start, ref int end, double from, double to)
        {
            var length = end - start;
            var first = start + (int)Math.Floor(from * length + 1e-9);
            var last = start + (int)Math.Ceiling(to * length - 1e-9);
            var limit = end;
            start = Math.Min(first, limit - 1);
            end = Math.Min(limit, Math.Max(last, start + 1));
        }
    }

    sealed class AmbientBars
    {
        const int Threshold = 18;
        AmbientCrop candidate = AmbientCrop.Full;
        int seen;

        public AmbientCrop Current = AmbientCrop.Full;

        static bool Bright(byte[] bgra, int x, int y)
        {
            var index = (y * AmbientZones.Columns + x) * 4;
            return Math.Max(bgra[index], Math.Max(bgra[index + 1], bgra[index + 2])) > Threshold;
        }

        static bool RowDark(byte[] bgra, int y)
        {
            var bright = 0;
            for (var x = 0; x < AmbientZones.Columns; x++)
                if (Bright(bgra, x, y)) bright++;
            return bright <= AmbientZones.Columns / 32;
        }

        static bool ColumnDark(byte[] bgra, int x)
        {
            var bright = 0;
            for (var y = 0; y < AmbientZones.Rows; y++)
                if (Bright(bgra, x, y)) bright++;
            return bright <= AmbientZones.Rows / 32;
        }

        public static AmbientCrop Detect(byte[] bgra)
        {
            int top = 0, bottom = 0, left = 0, right = 0;
            while (top < AmbientZones.Rows / 3 && RowDark(bgra, top)) top++;
            while (bottom < AmbientZones.Rows / 3 && RowDark(bgra, AmbientZones.Rows - 1 - bottom)) bottom++;
            while (left < AmbientZones.Columns / 3 && ColumnDark(bgra, left)) left++;
            while (right < AmbientZones.Columns / 3 && ColumnDark(bgra, AmbientZones.Columns - 1 - right)) right++;
            return new AmbientCrop { X = left, Y = top, Width = AmbientZones.Columns - left - right, Height = AmbientZones.Rows - top - bottom };
        }

        public AmbientCrop Observe(byte[] bgra, int confirmations)
        {
            var found = Detect(bgra);
            if (found.Same(candidate)) seen++;
            else
            {
                candidate = found;
                seen = 1;
            }
            if (seen >= confirmations || found.Covers(Current)) Current = candidate;
            return Current;
        }
    }

    static class AmbientColour
    {
        public static void Saturate(float[] rgb, int at, double boost)
        {
            var peak = Math.Max(rgb[at], Math.Max(rgb[at + 1], rgb[at + 2]));
            var low = Math.Min(rgb[at], Math.Min(rgb[at + 1], rgb[at + 2]));
            if (peak <= 0 || peak == low) return;
            var saturation = (peak - low) / peak;
            var ratio = Math.Min(1, saturation * boost) / saturation;
            for (var channel = 0; channel < 3; channel++) rgb[at + channel] = (float)(peak - (peak - rgb[at + channel]) * ratio);
        }

        public static Color Cap(Color colour, double cap) =>
            cap >= 1 ? colour : Color.FromRgb((byte)(colour.R * Math.Max(0, cap)), (byte)(colour.G * Math.Max(0, cap)), (byte)(colour.B * Math.Max(0, cap)));
    }

    sealed class AmbientField
    {
        readonly IList<int> zones;
        readonly IList<bool> reverse;
        readonly float[] target, shown;

        public AmbientField(IList<int> zones, IList<bool> reverse)
        {
            this.zones = zones;
            this.reverse = reverse;
            target = new float[zones.Sum() * 3];
            shown = new float[target.Length];
        }

        public void Aim(byte[] bgra, AmbientCrop crop, AmbientEdge edge, double saturation)
        {
            var led = 0;
            for (var zone = 0; zone < zones.Count; zone++)
                for (var index = 0; index < zones[zone]; index++, led++)
                {
                    if (edge == AmbientEdge.Screen && index > 0) Array.Copy(target, (led - 1) * 3, target, led * 3, 3);
                    else
                    {
                        var from = (double)index / zones[zone];
                        var to = (index + 1.0) / zones[zone];
                        if (reverse[zone]) AmbientSwap(ref from, ref to);
                        AmbientZones.Average(bgra, crop, edge, from, to, target, led * 3);
                        AmbientColour.Saturate(target, led * 3, saturation);
                    }
                }
        }

        static void AmbientSwap(ref double from, ref double to)
        {
            var flipped = 1 - to;
            to = 1 - from;
            from = flipped;
        }

        public void Settle(double dt, double tau)
        {
            var step = 1 - Math.Exp(-dt / tau);
            for (var index = 0; index < shown.Length; index++) shown[index] += (float)((target[index] - shown[index]) * step);
        }

        public void Snap() => Array.Copy(target, shown, target.Length);

        public void Darken() => Array.Clear(target, 0, target.Length);

        public Color Colour(int led) =>
            Color.FromRgb(Channel(shown[led * 3]), Channel(shown[led * 3 + 1]), Channel(shown[led * 3 + 2]));

        static byte Channel(float value) => (byte)Math.Min(255, Math.Max(0, value + 0.5f));
    }

    sealed class ScreenSampler : IDisposable
    {
        const int CaptureColumns = AmbientZones.Columns * 2, CaptureRows = AmbientZones.Rows * 2;
        const uint SrcCopy = 0x00CC0020, DesktopSwitch = 0x100;
        const int ColorOnColor = 3, HorizontalResolution = 8, VerticalResolution = 10, RefreshMilliseconds = 5000;

        [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateDC(string driver, string device, string output, IntPtr data);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr item);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr dc, int index);
        [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr destination, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, int sourceWidth, int sourceHeight, uint operation);

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader
        {
            public uint Size;
            public int Width, Height;
            public ushort Planes, BitCount;
            public uint Compression, SizeImage;
            public int XPixelsPerMeter, YPixelsPerMeter;
            public uint ColoursUsed, ColoursImportant;
        }

        readonly IntPtr memory, bitmap, previous, bits;
        readonly byte[] raw = new byte[CaptureColumns * CaptureRows * 4];
        IntPtr screen;
        string resolvedFor;
        int resolvedAt, width, height;

        public readonly byte[] Pixels = new byte[AmbientZones.Columns * AmbientZones.Rows * 4];

        public ScreenSampler()
        {
            var header = new BitmapHeader { Size = (uint)Marshal.SizeOf(typeof(BitmapHeader)), Width = CaptureColumns, Height = -CaptureRows, Planes = 1, BitCount = 32 };
            memory = CreateCompatibleDC(IntPtr.Zero);
            bitmap = CreateDIBSection(memory, ref header, 0, out bits, IntPtr.Zero, 0);
            previous = SelectObject(memory, bitmap);
            SetStretchBltMode(memory, ColorOnColor);
        }

        public static List<Dictionary<string, object>> Monitors() => Forms.Screen.AllScreens
            .Select(screen => new Dictionary<string, object> { ["id"] = screen.DeviceName, ["label"] = screen.DeviceName.Replace(@"\\.\", "") + " · " + screen.Bounds.Width + " × " + screen.Bounds.Height + (screen.Primary ? " · main" : ""), ["primary"] = screen.Primary })
            .ToList();

        public bool Grab(string display)
        {
            var desktop = OpenInputDesktop(0, false, DesktopSwitch);
            if (desktop == IntPtr.Zero) return false;
            CloseDesktop(desktop);
            if (screen == IntPtr.Zero || display != resolvedFor || Environment.TickCount - resolvedAt > RefreshMilliseconds) Resolve(display);
            if (screen == IntPtr.Zero) return false;
            if (!StretchBlt(memory, 0, 0, CaptureColumns, CaptureRows, screen, 0, 0, width, height, SrcCopy))
            {
                Release();
                return false;
            }
            Marshal.Copy(bits, raw, 0, raw.Length);
            Reduce();
            return true;
        }

        void Resolve(string display)
        {
            Release();
            var monitor = Forms.Screen.AllScreens.FirstOrDefault(candidate => candidate.DeviceName == display) ?? Forms.Screen.PrimaryScreen;
            screen = CreateDC(monitor.DeviceName, null, null, IntPtr.Zero);
            resolvedFor = display;
            resolvedAt = Environment.TickCount;
            if (screen == IntPtr.Zero) return;
            width = GetDeviceCaps(screen, HorizontalResolution);
            height = GetDeviceCaps(screen, VerticalResolution);
        }

        void Release()
        {
            if (screen != IntPtr.Zero) DeleteDC(screen);
            screen = IntPtr.Zero;
        }

        void Reduce()
        {
            for (var y = 0; y < AmbientZones.Rows; y++)
                for (var x = 0; x < AmbientZones.Columns; x++)
                {
                    var first = (y * 2 * CaptureColumns + x * 2) * 4;
                    var second = first + CaptureColumns * 4;
                    var into = (y * AmbientZones.Columns + x) * 4;
                    for (var channel = 0; channel < 3; channel++)
                        Pixels[into + channel] = (byte)((raw[first + channel] + raw[first + 4 + channel] + raw[second + channel] + raw[second + 4 + channel] + 2) / 4);
                }
        }

        public void Dispose()
        {
            Release();
            SelectObject(memory, previous);
            DeleteObject(bitmap);
            DeleteDC(memory);
        }
    }

    static class AmbientPreview
    {
        const int Across = 12, Down = 8;
        static readonly object Gate = new object();
        static ScreenSampler sampler;

        public static Dictionary<string, object> Read(Settings settings)
        {
            lock (Gate)
            {
                sampler = sampler ?? new ScreenSampler();
                var available = sampler.Grab(settings.AmbientDisplay);
                var result = new Dictionary<string, object> { ["monitors"] = ScreenSampler.Monitors(), ["available"] = available };
                if (!available) return result;
                var crop = settings.AmbientBlackBars ? AmbientBars.Detect(sampler.Pixels) : AmbientCrop.Full;
                List<string> Strip(AmbientEdge edge, int leds)
                {
                    var field = new AmbientField(new[] { leds }, new[] { false });
                    field.Aim(sampler.Pixels, crop, edge, settings.AmbientSaturation);
                    field.Snap();
                    return Enumerable.Range(0, leds).Select(led => LightingPayload.Hex(AmbientColour.Cap(field.Colour(led), settings.AmbientBrightness))).ToList();
                }
                result["top"] = Strip(AmbientEdge.Top, Across);
                result["bottom"] = Strip(AmbientEdge.Bottom, Across);
                result["left"] = Strip(AmbientEdge.Left, Down);
                result["right"] = Strip(AmbientEdge.Right, Down);
                result["bars"] = new Dictionary<string, object>
                {
                    ["x"] = (double)crop.X / AmbientZones.Columns,
                    ["y"] = (double)crop.Y / AmbientZones.Rows,
                    ["width"] = (double)crop.Width / AmbientZones.Columns,
                    ["height"] = (double)crop.Height / AmbientZones.Rows
                };
                return result;
            }
        }
    }

    sealed class AmbientLights : LightLoop
    {
        readonly Settings settings;
        readonly Dictionary<OpenRgbDevice, AmbientField> fields = new Dictionary<OpenRgbDevice, AmbientField>();
        readonly AmbientField whole = new AmbientField(new[] { 1 }, new[] { false });
        readonly AmbientBars bars = new AmbientBars();
        ScreenSampler sampler;
        double nextGrab, failedSince = -1;
        volatile int tone;

        public AmbientLights(OpenRgbClient client, Settings settings, string lighting, LightingProfile profile, Dictionary<string, DeviceWhite> whites)
            : base(client, lighting, profile, whites, "ambient", LConnect.OpenRgbIds(lighting), new List<string>())
        {
            this.settings = settings;
            foreach (var device in client.Devices) fields.Add(device, new AmbientField(device.Zones, device.Reverse));
            Begin();
        }

        public Color Tone => Color.FromRgb((byte)(tone >> 16), (byte)(tone >> 8), (byte)tone);

        protected override void Open() => sampler = new ScreenSampler();

        protected override void Close() => sampler.Dispose();

        protected override void Update(double now, double dt)
        {
            if (now >= nextGrab) Grab(now);
            var tau = Math.Max(0.02, settings.AmbientSmoothing);
            foreach (var field in fields.Values) field.Settle(dt, tau);
            whole.Settle(dt, tau);
            var screen = AmbientColour.Cap(whole.Colour(0), settings.AmbientBrightness);
            tone = screen.R << 16 | screen.G << 8 | screen.B;
        }

        void Grab(double now)
        {
            if (sampler.Grab(settings.AmbientDisplay))
            {
                failedSince = -1;
                var fps = Math.Max(5, Math.Min(60, settings.AmbientFps));
                nextGrab = now + 1.0 / fps;
                var crop = settings.AmbientBlackBars ? bars.Observe(sampler.Pixels, fps) : AmbientCrop.Full;
                foreach (var pair in fields) pair.Value.Aim(sampler.Pixels, crop, AmbientZones.EdgeOf(pair.Key.Type), settings.AmbientSaturation);
                whole.Aim(sampler.Pixels, crop, AmbientEdge.Screen, settings.AmbientSaturation);
                return;
            }
            if (failedSince < 0) failedSince = now;
            nextGrab = now + (now - failedSince < 1 ? 0.1 : 1);
            if (now - failedSince < 0.5) return;
            foreach (var field in fields.Values) field.Darken();
            whole.Darken();
        }

        protected override void Paint(OpenRgbDevice device)
        {
            var field = fields[device];
            var at = 22;
            var led = 0;
            for (var zone = 0; zone < device.Zones.Count; zone++)
                for (var index = 0; index < device.Zones[zone]; index++, led++, at += 4)
                {
                    var colour = Correct(device.Setting, WhiteCorrection.Correct(device.White, AmbientColour.Cap(field.Colour(led), settings.AmbientBrightness)), device.Warmth[zone]);
                    device.Packet[at] = colour.R;
                    device.Packet[at + 1] = colour.G;
                    device.Packet[at + 2] = colour.B;
                }
        }

        protected override double Tolerance(Glow glow) => 0;

        protected override FanLook LookOf(Glow glow) => null;
    }

    sealed class AmbientSync
    {
        readonly Settings settings;
        readonly CaseLighting lighting;
        readonly Func<CaseSwitches> switches;
        readonly Func<bool> musicWanted;
        readonly GlitchSync glitch;
        AmbientLights lights;
        bool starting;
        string lastFailure;

        public AmbientSync(Settings settings, CaseLighting lighting, Func<CaseSwitches> switches, Func<bool> musicWanted, GlitchSync glitch)
        {
            this.settings = settings;
            this.lighting = lighting;
            this.switches = switches;
            this.musicWanted = musicWanted;
            this.glitch = glitch;
            settings.Changed += Check;
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            tick.Tick += (s, e) => Check();
            tick.Start();
        }

        public bool Wanted { get; private set; }

        public AmbientLights Lights => lights;

        public void Check()
        {
            if (lights != null && lights.Failed) _ = Stop();
            Wanted = settings.Ambient && !switches().LightsOff && !lighting.Overriding && !musicWanted();
            if (Wanted && lights == null && !starting) Start(glitch.Stop());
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
                    lighting.Syncing = true;
                    lights = new AmbientLights(client, settings, snapshot, profile, whites);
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
                if (error.Message != lastFailure) Log.Write("ambient: " + error.Message);
                lastFailure = error.Message;
            }
            finally
            {
                starting = false;
            }
        }
    }
}
