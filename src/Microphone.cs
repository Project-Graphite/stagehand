using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

namespace Stagehand
{
    sealed class FifineMic : IDisposable
    {
        [DllImport("hid.dll")] static extern bool HidD_SetOutputReport(SafeFileHandle device, byte[] report, int length);
        [DllImport("hid.dll")] static extern bool HidD_GetInputReport(SafeFileHandle device, byte[] report, int length);

        const int ReportLength = 257;
        const int GainIndex = 2;
        public const int Leds = 12;
        const string Am8Pro = "vid_3142&pid_01a8&mi_04";
        static readonly Dictionary<string, byte> GainNodes = new Dictionary<string, byte> { { Am8Pro, 0x97 }, { "vid_3142&pid_a010&mi_04", 0x95 } };
        static readonly object Wire = new object();
        readonly SafeFileHandle handle;
        readonly byte gainNode;

        FifineMic(SafeFileHandle handle, string model)
        {
            this.handle = handle;
            gainNode = GainNodes[model];
            HasLights = model == Am8Pro;
        }

        public bool HasLights { get; }

        public static FifineMic Find()
        {
            foreach (var path in Hid.Paths())
            {
                var model = GainNodes.Keys.FirstOrDefault(key => path.Contains(key));
                if (model == null) continue;
                var handle = Hid.Open(path, false);
                return handle.IsInvalid ? null : new FifineMic(handle, model);
            }
            return null;
        }

        public void Dispose() => handle.Dispose();

        public double? GainDb => Values()?[GainIndex] / 100.0;

        public void SetGain(double db)
        {
            var value = (short)Math.Round(Math.Max(-20, Math.Min(12, db)) * 100);
            var request = new byte[ReportLength];
            request[1] = 0xA5; request[2] = 0x5A; request[3] = gainNode; request[4] = 3; request[5] = GainIndex;
            request[6] = (byte)(value & 0xFF); request[7] = (byte)((value >> 8) & 0xFF); request[8] = 0x16;
            lock (Wire) HidD_SetOutputReport(handle, request, request.Length);
            Thread.Sleep(15);
            if (Values()?[GainIndex] != value) throw new IOException("the microphone didn't take the change");
        }

        public void ShowLights(System.Windows.Media.Color[] colours)
        {
            var request = new byte[ReportLength];
            request[1] = 0xA5; request[2] = 0x5A; request[3] = 0xFE; request[4] = 2 + Leds * 3; request[5] = 0x0B; request[6] = Leds;
            for (var led = 0; led < Leds; led++)
            {
                request[7 + led * 3] = colours[led].R;
                request[8 + led * 3] = colours[led].G;
                request[9 + led * 3] = colours[led].B;
            }
            request[7 + Leds * 3] = 0x16;
            lock (Wire)
                if (!HidD_SetOutputReport(handle, request, request.Length)) throw new IOException("the microphone stopped taking colours");
        }

        public int? LightMode
        {
            get
            {
                var request = new byte[ReportLength];
                request[1] = 0xA5; request[2] = 0x5A; request[3] = 0xFE; request[5] = 0x16;
                for (var attempt = 0; attempt < 5; attempt++)
                {
                    var reply = new byte[ReportLength];
                    lock (Wire)
                    {
                        if (!HidD_SetOutputReport(handle, request, request.Length)) return null;
                        Thread.Sleep(15);
                        if (!HidD_GetInputReport(handle, reply, reply.Length) || reply[1] != 0xA5 || reply[2] != 0x5A || reply[3] != 0xFE || reply[4] == 0) continue;
                    }
                    return reply[5];
                }
                return null;
            }
        }

        public void SetLightMode(byte mode)
        {
            foreach (var command in new[] { new byte[] { 0x11, 1 }, new byte[] { 0x00, mode } })
            {
                var request = new byte[ReportLength];
                request[1] = 0xA5; request[2] = 0x5A; request[3] = 0xFE; request[4] = 2; request[5] = command[0]; request[6] = command[1]; request[7] = 0x16;
                lock (Wire)
                    if (!HidD_SetOutputReport(handle, request, request.Length)) throw new IOException("the microphone didn't take the light mode");
                Thread.Sleep(15);
            }
        }

        short[] Values()
        {
            var request = new byte[ReportLength];
            request[1] = 0xA5; request[2] = 0x5A; request[3] = gainNode; request[5] = 0x16;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                var reply = new byte[ReportLength];
                lock (Wire)
                {
                    if (!HidD_SetOutputReport(handle, request, request.Length)) return null;
                    Thread.Sleep(10);
                    if (!HidD_GetInputReport(handle, reply, reply.Length) || reply[1] != 0xA5 || reply[2] != 0x5A || reply[3] != gainNode || reply[5] != 0xFF) continue;
                }
                var values = new short[(reply[4] - 1) / 2];
                for (var i = 0; i < values.Length; i++) values[i] = BitConverter.ToInt16(reply, 6 + i * 2);
                return values.Length > GainIndex ? values : null;
            }
            return null;
        }
    }

    sealed class MicControl
    {
        readonly Settings settings;
        readonly object gate = new object();
        FifineMic device;
        DateTime searchAt = DateTime.MinValue;

        public MicControl(Settings settings, Dispatcher dispatcher)
        {
            this.settings = settings;
            settings.Changed += Apply;
            var tick = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Background, (s, e) => Apply(), dispatcher);
            tick.Start();
            Apply();
        }

        void Apply()
        {
            var gain = settings.MicGainDb;
            System.Threading.Tasks.Task.Run(() =>
            {
                lock (gate)
                {
                    if (!gain.HasValue)
                    {
                        Forget();
                        return;
                    }
                    try
                    {
                        if (device == null)
                        {
                            if (DateTime.UtcNow < searchAt) return;
                            searchAt = DateTime.UtcNow.AddSeconds(15);
                            device = FifineMic.Find();
                            if (device == null) return;
                        }
                        var current = device.GainDb;
                        if (current == null) Forget();
                        else if (Math.Abs(current.Value - gain.Value) > 0.005) device.SetGain(gain.Value);
                    }
                    catch (Exception error)
                    {
                        Log.Write("microphone: " + error);
                        Forget();
                    }
                }
            });
        }

        void Forget()
        {
            device?.Dispose();
            device = null;
        }
    }
}
