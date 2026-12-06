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

    sealed class ViaKeyboard : IDisposable
    {
        const int ReportLength = 65;
        const int MacroChunk = 28;
        const byte RgbMatrix = 3;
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
                    if (!pending.Wait(Math.Max(0, 500 - (int)deadline.ElapsedMilliseconds))) throw new IOException("the keyboard didn't answer");
                    pending = null;
                    var reply = incoming.Skip(1).ToArray();
                    if (reply[0] == 0xFF) throw new IOException("the keyboard doesn't support command " + command[0]);
                    if (Enumerable.Range(0, Math.Min(3, command.Length)).All(i => reply[i] == command[i])) return reply;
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
    }

    sealed class KeyboardLights
    {
        const double SaveAfterSeconds = 2;
        readonly Settings settings;
        readonly CaseFollower follower;
        readonly object gate = new object();
        ViaKeyboard device;
        DateTime searchAt = DateTime.MinValue;
        KeyboardLighting? shown, before;
        double changedAt = -1;

        public KeyboardLights(Settings settings, CaseFollower follower)
        {
            this.settings = settings;
            this.follower = follower;
            new Thread(Run) { IsBackground = true, Name = "keyboard lights" }.Start();
        }

        public void Stop()
        {
            lock (gate)
            {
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
            while (true)
            {
                var light = settings.KeyboardLight;
                Thread.Sleep(light.Mode == "Case" ? 33 : 250);
                lock (gate)
                {
                    if (light.Mode == "Off" && before == null)
                    {
                        Forget();
                        continue;
                    }
                    if (!Connect()) continue;
                    try
                    {
                        Step(light, clock.Elapsed.TotalSeconds);
                    }
                    catch (IOException error)
                    {
                        Log.Write("keyboard lights: " + error.Message);
                        Forget();
                    }
                }
            }
        }

        void Step(KeyboardLight light, double now)
        {
            if (light.Mode == "Case")
            {
                before = before ?? shown;
                Show(Target(light, now));
                return;
            }
            if (before is KeyboardLighting restore)
            {
                Show(restore);
                before = null;
            }
            if (light.Mode != "Own") return;
            var target = Target(light, now);
            if (!target.Equals(shown))
            {
                Show(target);
                changedAt = now;
            }
            else if (changedAt >= 0 && now - changedAt >= SaveAfterSeconds)
            {
                device.SaveLighting();
                changedAt = -1;
            }
        }

        void Show(KeyboardLighting lighting)
        {
            device.SetLighting(lighting, shown);
            shown = lighting;
        }

        KeyboardLighting Target(KeyboardLight light, double now)
        {
            var chosen = Graphite.ParseColor(light.Colour, Colors.White);
            var following = light.Mode == "Case";
            var dark = following && light.OffWithCase && follower.LightsOff;
            var colour = following ? follower.Frame(1, now, light.FollowGlitch, light.FollowMusic, chosen)[0] : chosen;
            var brightest = Math.Max(colour.R, Math.Max(colour.G, colour.B));
            var whiteness = brightest == 0 ? 1 : Math.Min(colour.R, Math.Min(colour.G, colour.B)) / (double)brightest;
            colour = CaseFollower.Mix(colour, LightLoop.Correct(new DeviceLighting { Red = light.Red, Green = light.Green, Blue = light.Blue }, colour, light.Warmth), whiteness);
            var top =Math.Max(colour.R, Math.Max(colour.G, colour.B));
            var low = Math.Min(colour.R, Math.Min(colour.G, colour.B));
            var span = (double)(top - low);
            var hue = span == 0 ? 0 : top == colour.R ? (colour.G - colour.B) / span : top == colour.G ? 2 + (colour.B - colour.R) / span : 4 + (colour.R - colour.G) / span;
            return new KeyboardLighting
            {
                Effect = (byte)(following ? 1 : light.Effect),
                Speed = (byte)Math.Round(light.Speed * 2.55),
                Brightness = dark ? (byte)0 : (byte)Math.Round(light.Brightness * 2.55 * (following ? top / 255.0 : 1)),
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
