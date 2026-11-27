using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Stagehand
{
    static class DisplayBacklight
    {
        const uint ReadState = 0x222000, WriteState = 0x22A008;
        const int StateSize = 0x38, BacklightOffset = 0x24;
        public const int Unknown = 0xFF;
        static readonly Guid InterfaceId = new Guid("1CA05180-A699-450A-9A0C-DE4FBE3DDD89");
        static readonly Guid HidInterfaceId = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");
        static string failure;

        [StructLayout(LayoutKind.Sequential)]
        struct HidCaps
        {
            public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
        }

        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, out HidCaps caps);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteFile(SafeFileHandle file, byte[] buffer, int length, out int written, IntPtr overlapped);

        [StructLayout(LayoutKind.Sequential)] struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }

        [DllImport("setupapi.dll", SetLastError = true)] static extern IntPtr SetupDiGetClassDevs(ref Guid classId, IntPtr enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid classId, int index, ref InterfaceData data);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int required, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize, byte[] output, int outputSize, out int returned, IntPtr overlapped);

        public static int? Read()
        {
            var state = ReadStateBytes();
            return state == null ? (int?)null : state[BacklightOffset];
        }

        public static bool Set(int percent)
        {
            var state = ReadStateBytes();
            if (state == null) return false;
            if (state[BacklightOffset] == percent) return true;
            state[BacklightOffset] = (byte)percent;
            using (var device = Open(0x40000000))
            {
                if (device == null) return Fail("can't open the display driver to write the backlight");
                if (!DeviceIoControl(device, WriteState, state, StateSize, null, 0, out _, IntPtr.Zero)) return Fail("backlight write failed: " + new Win32Exception().Message);
            }
            failure = null;
            return true;
        }

        public static bool SetPanel(int percent)
        {
            var path = FindPath(HidInterfaceId, "&mi_01");
            if (path == null) return Fail("can't find the screen's HID interface");
            using (var device = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (device.IsInvalid) return Fail("can't open the screen's HID interface: " + new Win32Exception().Message);
                if (!HidD_GetPreparsedData(device, out var preparsed)) return Fail("can't read the screen's HID report size");
                HidP_GetCaps(preparsed, out var caps);
                HidD_FreePreparsedData(preparsed);
                if (caps.OutputReportByteLength < 5) return Fail("the screen's HID report is too short");
                var report = new byte[caps.OutputReportByteLength];
                report[1] = 0xAA;
                report[2] = 0x55;
                report[3] = 0x30;
                report[4] = (byte)Math.Max(0, Math.Min(100, percent));
                if (!WriteFile(device, report, report.Length, out _, IntPtr.Zero)) return Fail("panel brightness write failed: " + new Win32Exception().Message);
            }
            failure = null;
            return true;
        }

        static byte[] ReadStateBytes()
        {
            using (var device = Open(0x80000000))
            {
                if (device == null)
                {
                    Fail("can't open the display driver to read the backlight");
                    return null;
                }
                var state = new byte[StateSize];
                if (!DeviceIoControl(device, ReadState, null, 0, state, StateSize, out _, IntPtr.Zero))
                {
                    Fail("backlight read failed: " + new Win32Exception().Message);
                    return null;
                }
                failure = null;
                return state;
            }
        }

        static bool Fail(string message)
        {
            if (message != failure) Log.Write("case screen brightness: " + message);
            failure = message;
            return false;
        }

        static SafeFileHandle Open(uint access)
        {
            var path = FindPath(InterfaceId, "");
            if (path == null) return null;
            var device = CreateFile(path, access, 3, IntPtr.Zero, 3, 0x80, IntPtr.Zero);
            return device.IsInvalid ? null : device;
        }

        static string FindPath(Guid interfaceId, string part)
        {
            var classId = interfaceId;
            var set = SetupDiGetClassDevs(ref classId, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (set == new IntPtr(-1)) return null;
            try
            {
                for (var index = 0; ; index++)
                {
                    var data = new InterfaceData { Size = Marshal.SizeOf(typeof(InterfaceData)) };
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref classId, index, ref data)) return null;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out var required, IntPtr.Zero);
                    var detail = Marshal.AllocHGlobal(required);
                    try
                    {
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(set, ref data, detail, required, out _, IntPtr.Zero)) continue;
                        var path = Marshal.PtrToStringUni(detail + 4);
                        if (path.IndexOf(LConnect.CaseScreenDisplayMode, StringComparison.OrdinalIgnoreCase) >= 0 && path.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return path;
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(detail);
                    }
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }
        }
    }
}
