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
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")] static extern bool HidD_SetOutputReport(SafeFileHandle device, byte[] report, int length);
        [DllImport("hid.dll")] static extern bool HidD_GetInputReport(SafeFileHandle device, byte[] report, int length);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, int index, ref InterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int required, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [StructLayout(LayoutKind.Sequential)] struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }

        const int ReportLength = 257;
        const int GainIndex = 2;
        static readonly Dictionary<string, byte> GainNodes = new Dictionary<string, byte> { { "vid_3142&pid_01a8&mi_04", 0x97 }, { "vid_3142&pid_a010&mi_04", 0x95 } };
        readonly SafeFileHandle handle;
        readonly byte gainNode;

        FifineMic(SafeFileHandle handle, byte gainNode)
        {
            this.handle = handle;
            this.gainNode = gainNode;
        }

        public static FifineMic Find()
        {
            HidD_GetHidGuid(out var hid);
            var set = SetupDiGetClassDevs(ref hid, IntPtr.Zero, IntPtr.Zero, 0x12);
            try
            {
                for (var index = 0; ; index++)
                {
                    var data = new InterfaceData { Size = Marshal.SizeOf(typeof(InterfaceData)) };
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hid, index, ref data)) return null;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out var size, IntPtr.Zero);
                    var detail = Marshal.AllocHGlobal(size);
                    Marshal.WriteInt32(detail, 8);
                    SetupDiGetDeviceInterfaceDetail(set, ref data, detail, size, out size, IntPtr.Zero);
                    var path = Marshal.PtrToStringUni(detail + 4);
                    Marshal.FreeHGlobal(detail);
                    var model = GainNodes.Keys.FirstOrDefault(key => path.ToLowerInvariant().Contains(key));
                    if (model == null) continue;
                    var handle = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (handle.IsInvalid) return null;
                    return new FifineMic(handle, GainNodes[model]);
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        public void Dispose() => handle.Dispose();

        public double? GainDb => Values()?[GainIndex] / 100.0;

        public void SetGain(double db)
        {
            var value = (short)Math.Round(Math.Max(-20, Math.Min(12, db)) * 100);
            var request = new byte[ReportLength];
            request[1] = 0xA5; request[2] = 0x5A; request[3] = gainNode; request[4] = 3; request[5] = GainIndex;
            request[6] = (byte)(value & 0xFF); request[7] = (byte)((value >> 8) & 0xFF); request[8] = 0x16;
            HidD_SetOutputReport(handle, request, request.Length);
            Thread.Sleep(15);
            if (Values()?[GainIndex] != value) throw new IOException("the microphone didn't take the change");
        }

        short[] Values()
        {
            var request = new byte[ReportLength];
            request[1] = 0xA5; request[2] = 0x5A; request[3] = gainNode; request[5] = 0x16;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                if (!HidD_SetOutputReport(handle, request, request.Length)) return null;
                Thread.Sleep(10);
                var reply = new byte[ReportLength];
                if (!HidD_GetInputReport(handle, reply, reply.Length) || reply[1] != 0xA5 || reply[2] != 0x5A || reply[3] != gainNode || reply[5] != 0xFF) continue;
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
                        else if (gain.HasValue && Math.Abs(current.Value - gain.Value) > 0.005) device.SetGain(gain.Value);
                    }
                    catch (IOException error)
                    {
                        Log.Write("microphone: " + error.Message);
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
