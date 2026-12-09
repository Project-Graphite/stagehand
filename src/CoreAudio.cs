using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace Stagehand
{
    static class CoreAudio
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            void EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
            void GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceCollection
        {
            void GetCount(out int count);
            void Item(int index, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            void Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
            void OpenPropertyStore(int access, out IPropertyStore store);
            void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            void GetCount(out int count);
            void GetAt(int index, out PropertyKey key);
            void GetValue(ref PropertyKey key, out PropVariant value);
        }

        [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid FormatId; public int PropertyId; }
        [StructLayout(LayoutKind.Explicit, Size = 24)] struct PropVariant { [FieldOffset(8)] public IntPtr Pointer; }
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant value);

        public const int Outputs = 0;
        public const int Microphones = 1;

        public static T ActivateOnSpeakers<T>()
        {
            ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 1, out var device);
            var iid = typeof(T).GUID;
            device.Activate(ref iid, 23, IntPtr.Zero, out var instance);
            return (T)instance;
        }

        public static string SpeakersId()
        {
            ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 1, out var device);
            device.GetId(out var id);
            return id;
        }

        static IEnumerable<KeyValuePair<string, IMMDevice>> Devices(int dataFlow)
        {
            ((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(dataFlow, 1, out var devices);
            devices.GetCount(out var count);
            var friendlyName = new PropertyKey { FormatId = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), PropertyId = 14 };
            for (var i = 0; i < count; i++)
            {
                devices.Item(i, out var device);
                device.OpenPropertyStore(0, out var store);
                store.GetValue(ref friendlyName, out var value);
                var name = Marshal.PtrToStringUni(value.Pointer);
                PropVariantClear(ref value);
                yield return new KeyValuePair<string, IMMDevice>(name, device);
            }
        }

        public static List<string> Names(int dataFlow) => Devices(dataFlow).Select(device => device.Key).ToList();

        public static List<T> Activate<T>(int dataFlow, ICollection<string> names)
        {
            var found = new List<T>();
            if (names.Count == 0) return found;
            var iid = typeof(T).GUID;
            foreach (var device in Devices(dataFlow))
            {
                if (!names.Contains(device.Key)) continue;
                device.Value.Activate(ref iid, 23, IntPtr.Zero, out var instance);
                found.Add((T)instance);
            }
            return found;
        }
    }
}
