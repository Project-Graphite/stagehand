using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;

namespace Stagehand
{
    struct KeyboardLighting
    {
        public byte Brightness, Effect, Speed, Hue, Saturation;
    }

    sealed class KeyboardBackup
    {
        public string Keyboard = "AL80";
        public ushort[] Keymap;
        public ushort[] Encoders;
        public byte[] Macros;
        public KeyboardLighting Lighting;
    }

    sealed class ViaKeyboard : IDisposable
    {
        const int ReportLength = 65;
        const int MacroChunk = 28;
        const byte RgbMatrix = 3;
        public const int Rows = 6, Columns = 15, Encoders = 1;
        static readonly string[] Models = { "vid_28e9&pid_30af&mi_01" };
        readonly FileStream stream;
        readonly byte[] incoming = new byte[ReportLength];
        Task<int> pending;

        ViaKeyboard(FileStream stream) => this.stream = stream;

        public static bool Matches(string path) => Models.Any(path.Contains);

        public static ViaKeyboard Find()
        {
            var path = Hid.Paths().FirstOrDefault(Matches);
            if (path == null) return null;
            var handle = Hid.Open(path, true);
            return handle.IsInvalid ? null : new ViaKeyboard(new FileStream(handle, FileAccess.ReadWrite, ReportLength, true));
        }

        public void Dispose() => stream.Dispose();

        public int HighestEffect()
        {
            var effect = Ask(0x08, RgbMatrix, 2)[3];
            ShowEffect(255);
            var highest = Ask(0x08, RgbMatrix, 2)[3];
            ShowEffect(effect);
            return highest;
        }

        public void ShowEffect(byte effect) => Ask(0x07, RgbMatrix, 2, effect);

        public KeyboardLighting ReadLighting()
        {
            var colour = Ask(0x08, RgbMatrix, 4);
            return new KeyboardLighting
            {
                Brightness = Ask(0x08, RgbMatrix, 1)[3],
                Effect = Ask(0x08, RgbMatrix, 2)[3],
                Speed = Ask(0x08, RgbMatrix, 3)[3],
                Hue = colour[3],
                Saturation = colour[4]
            };
        }

        public void SetLighting(KeyboardLighting lighting, KeyboardLighting? current)
        {
            if (current?.Effect != lighting.Effect) Ask(0x07, RgbMatrix, 2, lighting.Effect);
            if (current?.Brightness != lighting.Brightness) Ask(0x07, RgbMatrix, 1, lighting.Brightness);
            if (current?.Speed != lighting.Speed) Ask(0x07, RgbMatrix, 3, lighting.Speed);
            if (current?.Hue != lighting.Hue || current?.Saturation != lighting.Saturation) Ask(0x07, RgbMatrix, 4, lighting.Hue, lighting.Saturation);
        }

        public void SaveLighting() => Ask(0x09, RgbMatrix);

        public int LayerCount => Ask(0x11)[1];

        public ushort[] ReadKeymap(int layers)
        {
            var bytes = new byte[layers * Rows * Columns * 2];
            for (var offset = 0; offset < bytes.Length; offset += MacroChunk)
            {
                var length = (byte)Math.Min(MacroChunk, bytes.Length - offset);
                Array.Copy(Ask(0x12, (byte)(offset >> 8), (byte)offset, length), 4, bytes, offset, length);
            }
            return Enumerable.Range(0, bytes.Length / 2).Select(index => (ushort)((bytes[index * 2] << 8) | bytes[index * 2 + 1])).ToArray();
        }

        public void WriteKeymap(ushort[] keymap, Action<double> progress = null)
        {
            if (keymap.Length != LayerCount * Rows * Columns) throw new InvalidOperationException("The backup's keymap doesn't fit this keyboard.");
            var bytes = keymap.SelectMany(keycode => new[] { (byte)(keycode >> 8), (byte)keycode }).ToArray();
            for (var offset = 0; offset < bytes.Length; offset += MacroChunk)
            {
                var length = Math.Min(MacroChunk, bytes.Length - offset);
                Ask(new byte[] { 0x13, (byte)(offset >> 8), (byte)offset, (byte)length }.Concat(bytes.Skip(offset).Take(length)).ToArray());
                progress?.Invoke((offset + length) / (double)bytes.Length);
            }
        }

        public ushort SetKey(byte layer, byte row, byte column, ushort keycode)
        {
            Ask(0x05, layer, row, column, (byte)(keycode >> 8), (byte)keycode);
            var reply = Ask(0x04, layer, row, column);
            return (ushort)((reply[4] << 8) | reply[5]);
        }

        public ushort[] ReadEncoders(int layers)
        {
            try
            {
                return Enumerable.Range(0, layers * Encoders * 2).Select(index => ReadEncoder((byte)(index / (Encoders * 2)), (byte)(index / 2 % Encoders), index % 2 == 1)).ToArray();
            }
            catch (IOException error) when (error.Message.StartsWith("the keyboard doesn't support", StringComparison.Ordinal))
            {
                return null;
            }
        }

        ushort ReadEncoder(byte layer, byte encoder, bool clockwise)
        {
            var reply = Ask(0x14, layer, encoder, (byte)(clockwise ? 1 : 0));
            return (ushort)((reply[4] << 8) | reply[5]);
        }

        public ushort SetEncoder(byte layer, byte encoder, bool clockwise, ushort keycode)
        {
            Ask(0x15, layer, encoder, (byte)(clockwise ? 1 : 0), (byte)(keycode >> 8), (byte)keycode);
            return ReadEncoder(layer, encoder, clockwise);
        }

        public void WriteEncoders(ushort[] encoders, Action<double> progress = null)
        {
            if (encoders.Length != LayerCount * Encoders * 2) throw new InvalidOperationException("The backup's knob keys don't fit this keyboard.");
            for (var index = 0; index < encoders.Length; index++)
            {
                SetEncoder((byte)(index / (Encoders * 2)), (byte)(index / 2 % Encoders), index % 2 == 1, encoders[index]);
                progress?.Invoke((index + 1) / (double)encoders.Length);
            }
        }

        public bool[] PressedKeys()
        {
            var reply = Ask(0x02, 0x03, 0x00);
            var width = (Columns + 7) / 8;
            return Enumerable.Range(0, Rows * Columns).Select(index =>
            {
                var row = index / Columns;
                var column = index % Columns;
                return (reply[3 + row * width + width - 1 - column / 8] & (1 << (column % 8))) != 0;
            }).ToArray();
        }

        public int MacroCount => Ask(0x0C)[1];

        int MacroBufferSize()
        {
            var reply = Ask(0x0D);
            return (reply[1] << 8) | reply[2];
        }

        public byte[] ReadMacros()
        {
            var count = MacroCount;
            var size = MacroBufferSize();
            var buffer = new MemoryStream();
            var ended = 0;
            for (var offset = 0; offset < size && ended < count; offset += MacroChunk)
            {
                var length = (byte)Math.Min(MacroChunk, size - offset);
                var reply = Ask(0x0E,(byte)(offset >> 8), (byte)offset, length);
                for (var i = 0; i < length && ended < count; i++)
                {
                    buffer.WriteByte(reply[4 + i]);
                    if (reply[4 + i] == 0) ended++;
                }
            }
            return buffer.ToArray();
        }

        public void WriteMacros(byte[] macros)
        {
            var size = MacroBufferSize();
            if (macros.Length > size) throw new InvalidOperationException("The macros need " + macros.Length + " bytes and the keyboard holds " + size + ".");
            var last = size - 1;
            Ask(0x0F, (byte)(last >> 8), (byte)last, 1, 0xFF);
            for (var offset = 0; offset < macros.Length; offset += MacroChunk)
            {
                var length = Math.Min(MacroChunk, macros.Length - offset);
                Ask(new byte[] { 0x0F, (byte)(offset >> 8), (byte)offset, (byte)length }.Concat(macros.Skip(offset).Take(length)).ToArray());
            }
            Ask(0x0F, (byte)(last >> 8), (byte)last, 1, 0x00);
        }

        byte[] Ask(params byte[] command)
        {
            var report = new byte[ReportLength];
            command.CopyTo(report, 1);
            lock (stream)
            {
                stream.Write(report, 0, ReportLength);
                var deadline = Stopwatch.StartNew();
                while (true)
                {
                    pending = pending ?? stream.ReadAsync(incoming, 0, ReportLength);
                    bool answered;
                    try
                    {
                        answered = pending.Wait(Math.Max(0, 500 - (int)deadline.ElapsedMilliseconds));
                    }
                    catch (AggregateException error)
                    {
                        throw new IOException(error.InnerException.Message, error.InnerException);
                    }
                    if (!answered) throw new IOException("the keyboard didn't answer");
                    pending = null;
                    var reply = new byte[ReportLength - 1];
                    Array.Copy(incoming, 1, reply, 0, reply.Length);
                    if (reply[0] == 0xFF) throw new IOException("the keyboard doesn't support command " + command[0]);
                    var same = true;
                    for (var i = 0; i < Math.Min(3, command.Length); i++) same &= reply[i] == command[i];
                    if (same) return reply;
                }
            }
        }
    }

    sealed class KeyboardLight
    {
        public string Mode = "Off";
        public int Effect = 1;
        public int Speed = 50;
        public string Colour = "#FFFFFF";
        public int Brightness = 100;
        public bool OffWithCase = true;
        public bool FollowGlitch = true;
        public bool FollowMusic = true;
        public int Warmth = 0;
        public int Red = 100;
        public int Green = 100;
        public int Blue = 100;
        public DeviceWhite DimWhite;
    }

    sealed class KeyboardLights
    {
        const double SaveAfterSeconds = 2;
        const double DimLevel = 0.5;
        const int FollowOffPeak = 33;
        readonly Settings settings;
        readonly CaseFollower follower;
        readonly object gate = new object();
        ViaKeyboard device;
        DateTime searchAt = DateTime.MinValue;
        KeyboardLighting? shown, before;
        double changedAt = -1;
        bool stopped;

        public volatile KeyboardLight Override;

        public KeyboardLights(Settings settings, CaseFollower follower)
        {
            this.settings = settings;
            this.follower = follower;
            new Thread(Run) { IsBackground = true, Name = "keyboard lights" }.Start();
        }

        public void Reconnect()
        {
            lock (gate)
            {
                Forget();
                searchAt = DateTime.MinValue;
            }
        }

        public void Stop()
        {
            lock (gate)
            {
                stopped = true;
                if (device != null && before is KeyboardLighting restore)
                    try
                    {
                        device.SetLighting(restore, shown);
                    }
                    catch (IOException error)
                    {
                        Log.Write("keyboard lights: " + error.Message);
                    }
                Forget();
            }
        }

        void Run()
        {
            var clock = Stopwatch.StartNew();
            while (!stopped)
            {
                try
                {
                    var temporary = Override;
                    var light = temporary ?? settings.KeyboardLight;
                    var preview = settings.WhitePreview;
                    var whiteLevel = preview == "Keyboard" ? light.Brightness / 100.0 : preview == "KeyboardDim" ? DimLevel : (double?)null;
                    Thread.Sleep(light.Mode == "Case" || LivePreview.Active ? 60 : 250);
                    lock (gate)
                    {
                        if (stopped) return;
                        if (light.Mode == "Off" && before == null && whiteLevel == null)
                        {
                            Forget();
                            continue;
                        }
                        if (!Connect()) continue;
                        Step(light, clock.Elapsed.TotalSeconds, whiteLevel, temporary != null);
                    }
                }
                catch (Exception error)
                {
                    Log.Write("keyboard lights: " + error);
                    lock (gate) Forget();
                    Thread.Sleep(5000);
                }
            }
        }

        static bool Near(KeyboardLighting? previous, KeyboardLighting next)
        {
            if (!(previous is KeyboardLighting last) || last.Effect != next.Effect || last.Speed != next.Speed) return false;
            var hue = Math.Abs(last.Hue - next.Hue);
            var dim = last.Brightness == 0 || next.Brightness == 0;
            return Math.Min(hue, 256 - hue) <= 2 && Math.Abs(last.Saturation - next.Saturation) <= 2 && (dim ? last.Brightness == next.Brightness : Math.Abs(last.Brightness - next.Brightness) <= 2);
        }

        void Step(KeyboardLight light, double now, double? whiteLevel, bool temporary)
        {
            if (light.Mode == "Case" || whiteLevel != null || temporary)
            {
                before = before ?? shown;
                var frame = Target(light, now, whiteLevel);
                if (!Near(shown, frame)) Show(frame);
                return;
            }
            if (before is KeyboardLighting restore)
            {
                Show(restore);
                before = null;
            }
            if (light.Mode != "Own") return;
            var target = Target(light, now, null);
            if (!target.Equals(shown))
            {
                Show(target);
                changedAt = now;
            }
            else if (changedAt >= 0 && now - changedAt >= SaveAfterSeconds && !LivePreview.Active)
            {
                device.SaveLighting();
                changedAt = -1;
            }
        }

        internal static byte BrightnessCurve(double level) => (byte)Math.Round(3 + 252 * Math.Pow(level, 2.2));

        void Show(KeyboardLighting lighting)
        {
            device.SetLighting(lighting, shown);
            shown = lighting;
        }

        KeyboardLighting Target(KeyboardLight light, double now, double? whiteLevel)
        {
            var chosen = whiteLevel != null ? Colors.White : Graphite.ParseColor(light.Colour, Colors.White);
            var following = whiteLevel == null && light.Mode == "Case";
            var dark = following && light.OffWithCase && follower.LightsOff;
            var colour = following ? follower.Frame(1, now, light.FollowGlitch, light.FollowMusic, chosen, 1)[0] : chosen;
            var peak = Math.Max(colour.R, Math.Max(colour.G, colour.B));
            var level = whiteLevel ?? light.Brightness / 100.0 * (following ? peak / 255.0 : 1);
            var corrected = LightLoop.CorrectWhite(new DeviceLighting { Red = light.Red, Green = light.Green, Blue = light.Blue }, colour, light.Warmth);
            colour = light.DimWhite == null ? corrected : CaseFollower.Mix(light.DimWhite.Balance.Apply(colour), corrected, Math.Max(0, Math.Min(1, (level - DimLevel) / (1 - DimLevel))));
            var top = Math.Max(colour.R, Math.Max(colour.G, colour.B));
            var low = Math.Min(colour.R, Math.Min(colour.G, colour.B));
            var span = (double)(top - low);
            var hue = span == 0 ? 0 : top == colour.R ? (colour.G - colour.B) / span : top == colour.G ? 2 + (colour.B - colour.R) / span : 4 + (colour.R - colour.G) / span;
            return new KeyboardLighting
            {
                Effect = (byte)(following || whiteLevel != null ? 1 : light.Effect),
                Speed = (byte)Math.Round(light.Speed * 2.55),
                Brightness = dark || level <= 0 || following && peak <= FollowOffPeak ? (byte)0 : BrightnessCurve(level),
                Hue = (byte)Math.Round((hue / 6 + 1) % 1 * 255),
                Saturation = (byte)(top == 0 ? 0 : Math.Round(span / top * 255))
            };
        }

        bool Connect()
        {
            if (device != null) return true;
            if (DateTime.UtcNow < searchAt) return false;
            searchAt = DateTime.UtcNow.AddSeconds(15);
            device = ViaKeyboard.Find();
            if (device == null) return false;
            try
            {
                shown = device.ReadLighting();
                return true;
            }
            catch (IOException error)
            {
                Log.Write("keyboard lights: " + error.Message);
                Forget();
                return false;
            }
        }

        void Forget()
        {
            device?.Dispose();
            device = null;
            shown = null;
            changedAt = -1;
        }
    }
}
