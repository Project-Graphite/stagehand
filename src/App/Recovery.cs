using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Stagehand
{
    static class AgentRestart
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int RegisterApplicationRestart(string commandLine, int flags);

        public static void Register()
        {
            var result = RegisterApplicationRestart("--agent", 4 | 8);
            if (result != 0) Log.Write("agent restart registration failed: 0x" + result.ToString("X8"));
        }
    }

    sealed class Recovery
    {
        const int WmDeviceChange = 0x219, DeviceArrival = 0x8000, DeviceInterface = 5;
        static readonly Guid HidClass = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
        readonly DispatcherTimer settle;
        readonly Func<Task> recover;
        bool recovering, again;
        bool? lConnectUp;

        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr RegisterDeviceNotification(IntPtr recipient, ref DeviceInterfaceFilter filter, int flags);
        [StructLayout(LayoutKind.Sequential)] struct DeviceInterfaceFilter { public int Size, DeviceType, Reserved; public Guid Class; public short Name; }

        public Recovery(Dispatcher dispatcher, Func<Task> recover)
        {
            this.recover = recover;
            settle = new DispatcherTimer(TimeSpan.FromSeconds(3), DispatcherPriority.Normal, (s, e) =>
            {
                settle.Stop();
                _ = RecoverAsync();
            }, dispatcher);
            settle.Stop();
            SystemEvents.PowerModeChanged += (s, e) =>
            {
                if (e.Mode == PowerModes.Resume) dispatcher.BeginInvoke(new Action(() => Trigger("resume")));
            };
            var window = new HwndSource(new HwndSourceParameters("Stagehand devices") { WindowStyle = 0 });
            window.AddHook((IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled) =>
            {
                if (message == WmDeviceChange && wParam.ToInt64() == DeviceArrival) Trigger("device arrival");
                return IntPtr.Zero;
            });
            var filter = new DeviceInterfaceFilter { DeviceType = DeviceInterface, Class = HidClass };
            filter.Size = Marshal.SizeOf(filter);
            if (RegisterDeviceNotification(window.Handle, ref filter, 0) == IntPtr.Zero) Log.Write("device notifications failed: " + Marshal.GetLastWin32Error());
            _ = WatchLConnectAsync();
        }

        void Trigger(string reason)
        {
            Log.Write("recovery: " + reason);
            settle.Stop();
            settle.Start();
        }

        async Task WatchLConnectAsync()
        {
            while (true)
            {
                var up = await LConnect.Available();
                if (up && lConnectUp == false) Trigger("L-Connect is back");
                lConnectUp = up;
                await Task.Delay(TimeSpan.FromSeconds(15));
            }
        }

        async Task RecoverAsync()
        {
            if (recovering)
            {
                again = true;
                return;
            }
            recovering = true;
            try
            {
                do
                {
                    again = false;
                    await recover();
                }
                while (again);
            }
            finally
            {
                recovering = false;
            }
        }
    }
}
