using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Stagehand
{
    static class Hid
    {
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, int index, ref InterfaceData data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, out int required, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [StructLayout(LayoutKind.Sequential)] struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }

        public static IEnumerable<string> Paths()
        {
            HidD_GetHidGuid(out var hid);
            var set = SetupDiGetClassDevs(ref hid, IntPtr.Zero, IntPtr.Zero, 0x12);
            try
            {
                for (var index = 0; ; index++)
                {
                    var data = new InterfaceData { Size = Marshal.SizeOf(typeof(InterfaceData)) };
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hid, index, ref data)) yield break;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out var size, IntPtr.Zero);
                    var detail = Marshal.AllocHGlobal(size);
                    Marshal.WriteInt32(detail, 8);
                    SetupDiGetDeviceInterfaceDetail(set, ref data, detail, size, out size, IntPtr.Zero);
                    var path = Marshal.PtrToStringUni(detail + 4);
                    Marshal.FreeHGlobal(detail);
                    yield return path.ToLowerInvariant();
                }
            }
            finally
            {
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        public static SafeFileHandle Open(string path, bool overlapped) => CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, overlapped ? 0x40000000u : 0, IntPtr.Zero);
    }
}
