using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Stagehand
{
    sealed class Gaming
    {
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        const int FullScreenWindow = 2, ExclusiveFullScreen = 3;
        readonly LyricsWindow window;
        readonly HardwareMonitor hardware = new HardwareMonitor();

        public bool GameRunning { get; private set; }

        public double? GpuTemperature { get; private set; }

        public Gaming(LyricsWindow window)
        {
            this.window = window;
        }

        public static string ForegroundProcess()
        {
            GetWindowThreadProcessId(GetForegroundWindow(), out var processId);
            try
            {
                return Process.GetProcessById((int)processId).ProcessName;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public void Sample(bool watchGame, bool watchGpu)
        {
            var reading = watchGame || watchGpu || window.ShowsPc ? hardware.Read() : new HardwareReading();
            GameRunning = watchGame && LooksLikeGame(reading);
            GpuTemperature = reading.GpuTemperature;
            if (GameRunning || window.ShowsPc) window.SetHardware(reading);
        }

        bool LooksLikeGame(HardwareReading reading)
        {
            if (SHQueryUserNotificationState(out var state) != 0) return false;
            if (state == ExclusiveFullScreen) return true;
            if (state != FullScreenWindow) return false;
            var name = ForegroundProcess();
            if (name == null) return false;
            if (string.Equals(name, AppVolume.ProcessName(window.Player.AppId), StringComparison.OrdinalIgnoreCase)) return false;
            return !hardware.HasGpu || reading.GpuLoad >= 30;
        }
    }
}
