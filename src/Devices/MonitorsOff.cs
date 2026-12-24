using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Stagehand
{
    sealed class MonitorsOff
    {
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint count, uint size);
        [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr input, uint command, IntPtr data, ref uint size, uint headerSize);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, StringBuilder data, ref uint size);
        [DllImport("user32.dll")] static extern IntPtr RegisterPowerSettingNotification(IntPtr window, ref Guid setting, int flags);
        [DllImport("user32.dll")] static extern bool UnregisterPowerSettingNotification(IntPtr notification);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, uint data, UIntPtr extra);

        [StructLayout(LayoutKind.Sequential)] struct RawInputDevice { public ushort UsagePage, Usage; public uint Flags; public IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)] struct RawInputHeader { public uint Type, Size; public IntPtr Device, WParam; }
        [StructLayout(LayoutKind.Sequential)] struct RawMouse { public ushort Flags, Padding, ButtonFlags, ButtonData; public uint RawButtons; public int LastX, LastY; public uint ExtraInformation; }

        const int WM_POWERBROADCAST = 0x218, PBT_POWERSETTINGCHANGE = 0x8013, WM_INPUT = 0xFF;
        const uint RIDEV_REMOVE = 0x1, RIDEV_INPUTSINK = 0x100;

        readonly HwndSource window = new HwndSource(0, 0, 0, 0, 0, "Stagehand monitors off", IntPtr.Zero);
        readonly TaskCompletionSource<string> ended = new TaskCompletionSource<string>();
        readonly DispatcherTimer decide = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        readonly DispatcherTimer giveUp = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        readonly IntPtr displayNotification;
        static readonly DispatcherTimer viewing = new DispatcherTimer();
        static MonitorsOff running;
        bool armed;
        int reblanks;
        string lastIgnored = "no input";

        public static async Task UntilWokenAsync()
        {
            await Task.Delay(500);
            running = new MonitorsOff();
            try
            {
                Log.Write("monitors off: " + await running.ended.Task);
            }
            finally
            {
                running.Close();
                running = null;
            }
        }

        public static void Wake()
        {
            mouse_event(1, 1, 0, 0, UIntPtr.Zero);
            mouse_event(1, -1, 0, 0, UIntPtr.Zero);
            running?.ended.TrySetResult("woken by another app");
        }

        public static void View(TimeSpan time)
        {
            var viewed = viewing.IsEnabled;
            viewing.Stop();
            if (time > TimeSpan.Zero)
            {
                viewing.Interval = time;
                viewing.Start();
                running?.decide.Stop();
            }
            else if (viewed) running?.Blank();
        }

        public static bool Ignores(bool viewed, bool injected, bool empty) => empty || (viewed && injected);

        MonitorsOff()
        {
            window.AddHook(OnMessage);
            if (!RegisterRawInputDevices(InputDevices(RIDEV_INPUTSINK, window.Handle), 2, (uint)Marshal.SizeOf(typeof(RawInputDevice))))
            {
                var error = Marshal.GetLastWin32Error();
                window.Dispose();
                throw new InvalidOperationException("RegisterRawInputDevices failed: " + error);
            }
            var displayState = new Guid("6FE69556-704A-47A0-8F24-C28D936FDA47");
            displayNotification = RegisterPowerSettingNotification(window.Handle, ref displayState, 0);
            decide.Tick += (s, e) =>
            {
                decide.Stop();
                reblanks++;
                Log.Write("monitors off: ignored wake, re-blanked (" + lastIgnored + ")");
                lastIgnored = "no input";
                Blank();
            };
            viewing.Tick += OnViewingEnded;
            giveUp.Tick += (s, e) =>
            {
                giveUp.Stop();
                if (!armed) ended.TrySetResult("the monitors never turned off");
            };
            if (viewing.IsEnabled) armed = true;
            else Blank();
        }

        void OnViewingEnded(object sender, EventArgs e)
        {
            viewing.Stop();
            Blank();
        }

        static RawInputDevice[] InputDevices(uint flags, IntPtr target) => new[]
        {
            new RawInputDevice { UsagePage = 1, Usage = 2, Flags = flags, Target = target },
            new RawInputDevice { UsagePage = 1, Usage = 6, Flags = flags, Target = target }
        };

        void Blank()
        {
            if (!armed) giveUp.Start();
            PostMessage(new IntPtr(0xFFFF), 0x0112, new IntPtr(0xF170), new IntPtr(2));
        }

        void Close()
        {
            viewing.Tick -= OnViewingEnded;
            decide.Stop();
            giveUp.Stop();
            RegisterRawInputDevices(InputDevices(RIDEV_REMOVE, IntPtr.Zero), 2, (uint)Marshal.SizeOf(typeof(RawInputDevice)));
            UnregisterPowerSettingNotification(displayNotification);
            window.Dispose();
        }

        IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (ended.Task.IsCompleted) return IntPtr.Zero;
            if (message == WM_POWERBROADCAST && wParam.ToInt64() == PBT_POWERSETTINGCHANGE)
            {
                if (Marshal.ReadInt32(lParam, 20) == 0)
                {
                    armed = true;
                    giveUp.Stop();
                }
                else if (armed && !viewing.IsEnabled) decide.Start();
            }
            else if (message == WM_INPUT && armed) OnInput(lParam);
            return IntPtr.Zero;
        }

        void OnInput(IntPtr input)
        {
            var headerSize = (uint)Marshal.SizeOf(typeof(RawInputHeader));
            uint size = 0;
            GetRawInputData(input, 0x10000003, IntPtr.Zero, ref size, headerSize);
            var buffer = Marshal.AllocHGlobal((int)size);
            try
            {
                if (GetRawInputData(input, 0x10000003, buffer, ref size, headerSize) != size) return;
                var header = Marshal.PtrToStructure<RawInputHeader>(buffer);
                if (Ignores(viewing.IsEnabled, header.Device == IntPtr.Zero, header.Type == 0 && Empty(Marshal.PtrToStructure<RawMouse>(buffer + (int)headerSize))))
                {
                    lastIgnored = "input at " + DateTime.Now.ToString("HH:mm:ss.fff") + " from " + DeviceName(header.Device);
                    return;
                }
                decide.Stop();
                ended.TrySetResult("woken by real input; " + reblanks + " ignored wake(s) re-blanked");
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        static bool Empty(RawMouse mouse) => mouse.LastX == 0 && mouse.LastY == 0 && mouse.ButtonFlags == 0 && mouse.Flags == 0;

        static string DeviceName(IntPtr device)
        {
            if (device == IntPtr.Zero) return "software-injected";
            uint size = 0;
            GetRawInputDeviceInfo(device, 0x20000007, null, ref size);
            var name = new StringBuilder((int)size + 1);
            GetRawInputDeviceInfo(device, 0x20000007, name, ref size);
            return name.ToString();
        }
    }
}
