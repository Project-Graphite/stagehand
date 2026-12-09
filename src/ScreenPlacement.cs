using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Forms = System.Windows.Forms;

namespace Stagehand
{
    static class ScreenPlacement
    {
        const int GWL_EXSTYLE = -20;
        const long WS_EX_TOOLWINDOW = 0x80;
        const long WS_EX_NOACTIVATE = 0x08000000;
        const long WS_EX_APPWINDOW = 0x40000;
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const uint SWP_NOACTIVATE = 0x10;
        const uint SWP_SHOWWINDOW = 0x40;

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int hookType, HookProc callback, IntPtr module, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern IntPtr SetTimer(IntPtr window, IntPtr id, uint milliseconds, IntPtr callback);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int size);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT value, int size);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr module, WinEventProc callback, uint process, uint thread, uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] static extern int GetMessage(out MSG message, IntPtr hwnd, uint filterMin, uint filterMax);
        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr param);
        delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
        delegate void WinEventProc(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint thread, uint time);
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr Hwnd; public uint Message; public IntPtr WParam, LParam; public uint Time; public POINT Point; }
        const int SW_SHOWMAXIMIZED = 3, SW_RESTORE = 9;
        const int DWMWA_CLOAKED = 14, DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        const uint SWP_NOSIZE = 0x1, SWP_NOZORDER = 0x4;
        const uint EVENT_SYSTEM_MOVESIZESTART = 0x000A, EVENT_SYSTEM_MOVESIZEEND = 0x000B, EVENT_OBJECT_SHOW = 0x8002, EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        const uint WINEVENT_SKIPOWNPROCESS = 0x2;
        const int OBJID_WINDOW = 0;
        const uint GA_ROOT = 2;

        const uint GuardCheckMilliseconds = 1000;
        const int WH_MOUSE_LL = 14;
        const uint WM_TIMER = 0x0113, WM_MOUSEMOVE = 0x0200;
        static readonly uint OwnProcess = (uint)Process.GetCurrentProcess().Id;
        static readonly string[] ShellClasses = { "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Progman", "WorkerW" };
        static readonly WinEventProc WindowEvent = OnWindowEvent;
        static readonly HookProc MouseEvent = OnMouseEvent;
        static volatile Forms.Screen lyricsScreen;
        static IntPtr draggedWindow, mouseHook;
        static string sweptFor;

        public static volatile bool CursorGuardEnabled = true;
        public static volatile bool WindowGuardEnabled = true;
        public static volatile string PreferredDisplay = "";

        public static Forms.Screen FindLyricsScreen() => FindLyricsScreen(PreferredDisplay);

        public static Forms.Screen FindLyricsScreen(string preferredDisplay)
        {
            var screens = Forms.Screen.AllScreens.Where(s => !s.Primary).ToList();
            return screens.FirstOrDefault(s => s.DeviceName == preferredDisplay)
                ?? screens.FirstOrDefault(s => (double)s.Bounds.Width / s.Bounds.Height > 3.5);
        }

        public static void ApplyWindowStyles(IntPtr hwnd)
        {
            var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            style = (style | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE) & ~WS_EX_APPWINDOW;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }

        public static void PlaceOn(IntPtr hwnd, System.Drawing.Rectangle bounds)
        {
            SetWindowPos(hwnd, HWND_TOPMOST, bounds.X, bounds.Y, bounds.Width, bounds.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }

        public static void StartScreenGuard()
        {
            new Thread(() =>
            {
                foreach (var eventType in new[] { EVENT_SYSTEM_MOVESIZESTART, EVENT_SYSTEM_MOVESIZEEND, EVENT_OBJECT_SHOW, EVENT_OBJECT_LOCATIONCHANGE })
                    SetWinEventHook(eventType, eventType, IntPtr.Zero, WindowEvent, 0, 0, WINEVENT_SKIPOWNPROCESS);
                SetTimer(IntPtr.Zero, IntPtr.Zero, GuardCheckMilliseconds, IntPtr.Zero);
                SyncGuards();
                while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
                    if (message.Message == WM_TIMER) SyncGuards();
            }) { IsBackground = true, Name = "window watch" }.Start();
        }

        static void SyncGuards()
        {
            var lyrics = lyricsScreen = FindLyricsScreen();
            var swept = lyrics != null && WindowGuardEnabled ? lyrics.DeviceName + lyrics.Bounds : null;
            if (swept != null && swept != sweptFor) MoveWindowsOff(lyrics);
            sweptFor = swept;
            if (lyrics != null && CursorGuardEnabled && mouseHook == IntPtr.Zero) mouseHook = SetWindowsHookEx(WH_MOUSE_LL, MouseEvent, GetModuleHandle(null), 0);
            else if ((lyrics == null || !CursorGuardEnabled) && mouseHook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(mouseHook);
                mouseHook = IntPtr.Zero;
            }
        }

        static IntPtr OnMouseEvent(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0 && wParam == (IntPtr)WM_MOUSEMOVE && CursorGuardEnabled && lyricsScreen is Forms.Screen lyrics)
            {
                var point = new POINT { X = Marshal.ReadInt32(lParam), Y = Marshal.ReadInt32(lParam, 4) };
                if (lyrics.Bounds.Contains(point.X, point.Y))
                {
                    MoveCursorOff(lyrics, point);
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        }

        static void OnWindowEvent(IntPtr hook, uint eventType, IntPtr hwnd, int objectId, int childId, uint thread, uint time)
        {
            if (objectId != OBJID_WINDOW || childId != 0 || GetAncestor(hwnd, GA_ROOT) != hwnd) return;
            if (eventType == EVENT_SYSTEM_MOVESIZESTART)
            {
                draggedWindow = hwnd;
                return;
            }
            if (eventType == EVENT_SYSTEM_MOVESIZEEND) draggedWindow = IntPtr.Zero;
            else if (hwnd == draggedWindow) return;
            var lyrics = lyricsScreen;
            if (lyrics != null && WindowGuardEnabled) MoveOff(hwnd, lyrics);
        }

        static void MoveCursorOff(Forms.Screen lyrics, POINT p)
        {
            var home = Forms.Screen.AllScreens.Where(s => s.DeviceName != lyrics.DeviceName).OrderBy(s => Distance(s.Bounds, p.X, p.Y)).FirstOrDefault();
            if (home == null) return;
            var b = home.Bounds;
            SetCursorPos(Math.Max(b.Left, Math.Min(b.Right - 1, p.X)), Math.Max(b.Top, Math.Min(b.Bottom - 1, p.Y)));
        }

        static void MoveWindowsOff(Forms.Screen lyrics)
        {
            EnumWindows((hwnd, param) =>
            {
                if (hwnd != draggedWindow) MoveOff(hwnd, lyrics);
                return true;
            }, IntPtr.Zero);
        }

        static void MoveOff(IntPtr hwnd, Forms.Screen lyrics)
        {
            if (!IsWindowVisible(hwnd) || IsIconic(hwnd)) return;
            if (!GetWindowRect(hwnd, out var rect)) return;
            var frame = DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out RECT visible, Marshal.SizeOf(typeof(RECT))) == 0 ? visible : rect;
            var bounds = System.Drawing.Rectangle.FromLTRB(frame.Left, frame.Top, frame.Right, frame.Bottom);
            if (!bounds.IntersectsWith(lyrics.Bounds)) return;
            if ((GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOOLWINDOW) != 0) return;
            if (GetWindowThreadProcessId(hwnd, out var processId) == 0 || processId == OwnProcess) return;
            if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0) return;
            var className = new StringBuilder(64);
            GetClassName(hwnd, className, className.Capacity);
            if (ShellClasses.Contains(className.ToString())) return;
            if (!lyrics.Bounds.Contains(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2) && NudgeOff(hwnd, rect, bounds, lyrics)) return;
            var home = Forms.Screen.PrimaryScreen;
            if (home.Bounds == lyrics.Bounds) return;

            var maximized = IsZoomed(hwnd);
            if (maximized) ShowWindow(hwnd, SW_RESTORE);
            GetWindowRect(hwnd, out rect);
            var area = home.WorkingArea;
            var width = Math.Min(rect.Right - rect.Left, area.Width);
            var height = Math.Min(rect.Bottom - rect.Top, area.Height);
            SetWindowPos(hwnd, IntPtr.Zero, area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2, width, height, SWP_NOZORDER | SWP_NOACTIVATE);
            if (maximized) ShowWindow(hwnd, SW_SHOWMAXIMIZED);
        }

        static bool NudgeOff(IntPtr hwnd, RECT rect, System.Drawing.Rectangle frame, Forms.Screen lyrics)
        {
            var screen = lyrics.Bounds;
            var shift = new[]
                {
                    new System.Drawing.Point(screen.Left - frame.Right, 0),
                    new System.Drawing.Point(screen.Right - frame.Left, 0),
                    new System.Drawing.Point(0, screen.Top - frame.Bottom),
                    new System.Drawing.Point(0, screen.Bottom - frame.Top)
                }
                .Where(offset =>
                {
                    var moved = frame;
                    moved.Offset(offset);
                    return !moved.IntersectsWith(screen) && Forms.Screen.AllScreens.Any(other => other.DeviceName != lyrics.DeviceName && other.WorkingArea.Contains(moved.X + moved.Width / 2, moved.Y + moved.Height / 2));
                })
                .OrderBy(offset => Math.Abs(offset.X) + Math.Abs(offset.Y))
                .Cast<System.Drawing.Point?>()
                .FirstOrDefault();
            if (shift == null) return false;
            SetWindowPos(hwnd, IntPtr.Zero, rect.Left + shift.Value.X, rect.Top + shift.Value.Y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            return true;
        }

        static double Distance(System.Drawing.Rectangle r, int x, int y)
        {
            var dx = Math.Max(Math.Max(r.Left - x, 0), x - r.Right + 1);
            var dy = Math.Max(Math.Max(r.Top - y, 0), y - r.Bottom + 1);
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
