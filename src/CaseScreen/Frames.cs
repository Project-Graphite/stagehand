using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;

namespace Stagehand
{
    sealed class FrameReading
    {
        public string App = "";
        public double? Fps, FrameMs, LowOne, LowTenth;
    }

    enum FrameStatus { Off, Running, NeedsPermission, Failed }

    sealed class FrameMonitor
    {
        delegate void RecordCallback(IntPtr record);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int StartTraceW(out ulong session, string name, IntPtr properties);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int ControlTraceW(ulong session, string name, IntPtr properties, uint code);
        [DllImport("advapi32.dll")] static extern int EnableTraceEx2(ulong session, ref Guid provider, uint code, byte level, ulong matchAny, ulong matchAll, uint timeout, IntPtr parameters);
        [DllImport("advapi32.dll", SetLastError = true)] static extern ulong OpenTraceW(IntPtr logfile);
        [DllImport("advapi32.dll")] static extern int ProcessTrace(ulong[] handles, uint count, IntPtr start, IntPtr end);
        [DllImport("advapi32.dll")] static extern int CloseTrace(ulong handle);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr window, StringBuilder text, int length);

        const string SessionName = "Stagehand frame times", PerformanceLogUsers = "S-1-5-32-559";
        static readonly Guid Dxgi = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9"), D3d9 = new Guid("783ACA0A-790E-4D7F-8451-AA850511C6B9");
        const ushort DxgiPresentStart = 42, DxgiOverlayPresentStart = 55, D3d9PresentStart = 1;
        const int PropertiesSize = 120, NameRoom = 2048, LogfileSize = 448;
        const int WnodeBufferSize = 0, WnodeClientContext = 40, WnodeFlags = 44, LogFileMode = 64, FlushTimer = 68, LoggerNameOffset = 116;
        const int LogfileLoggerName = 8, LogfileProcessTraceMode = 28, LogfileRecordCallback = 424;
        const int RecordProcessId = 12, RecordTimeStamp = 16, RecordProviderId = 24, RecordEventId = 40;
        const int QueryPerformanceCounter = 1, TracedGuid = 0x20000, RealTimeMode = 0x100, RealTimeProcessing = 0x100, EventRecordProcessing = 0x10000000;
        const uint StopControl = 1, EnableControl = 1;
        const byte InformationLevel = 4;
        const int AccessDenied = 5;
        const ulong InvalidTrace = ulong.MaxValue;
        static readonly long Window = TimeSpan.FromSeconds(30).Ticks, Recent = TimeSpan.FromSeconds(1).Ticks, Stale = TimeSpan.FromSeconds(2).Ticks;

        readonly object gate = new object();
        readonly Dictionary<int, Queue<long>> presents = new Dictionary<int, Queue<long>>();
        readonly RecordCallback callback;
        ulong session, trace;
        IntPtr logfile, loggerName;
        Thread reader;

        public FrameMonitor()
        {
            callback = OnRecord;
        }

        public FrameStatus Status { get; private set; }

        public static bool Allowed
        {
            get
            {
                using (var identity = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator) || identity.Groups.Any(group => group.Value == PerformanceLogUsers);
            }
        }

        public static bool Allow()
        {
            string user;
            using (var identity = WindowsIdentity.GetCurrent()) user = identity.Name.Replace("'", "''");
            var command = "try { Add-LocalGroupMember -SID " + PerformanceLogUsers + " -Member '" + user + "' -ErrorAction Stop } catch [Microsoft.PowerShell.Commands.MemberExistsException] { }";
            try
            {
                using (var process = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -Command \"" + command + "\"") { Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden }))
                {
                    process.WaitForExit();
                    return process.ExitCode == 0;
                }
            }
            catch (Win32Exception)
            {
                return false;
            }
        }

        static int WithProperties(Func<IntPtr, int> call)
        {
            var size = PropertiesSize + NameRoom;
            var properties = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.Copy(new byte[size], 0, properties, size);
                Marshal.WriteInt32(properties, WnodeBufferSize, size);
                Marshal.WriteInt32(properties, WnodeClientContext, QueryPerformanceCounter);
                Marshal.WriteInt32(properties, WnodeFlags, TracedGuid);
                Marshal.WriteInt32(properties, LogFileMode, RealTimeMode);
                Marshal.WriteInt32(properties, FlushTimer, 1);
                Marshal.WriteInt32(properties, LoggerNameOffset, PropertiesSize);
                return call(properties);
            }
            finally
            {
                Marshal.FreeHGlobal(properties);
            }
        }

        public void Start()
        {
            if (Status == FrameStatus.Running) return;
            WithProperties(properties => ControlTraceW(0, SessionName, properties, StopControl));
            var started = WithProperties(properties => StartTraceW(out session, SessionName, properties));
            if (started != 0)
            {
                if (started != AccessDenied && Status != FrameStatus.Failed) Log.Write("frame times: StartTrace failed with " + started);
                Status = started == AccessDenied ? FrameStatus.NeedsPermission : FrameStatus.Failed;
                return;
            }
            foreach (var provider in new[] { Dxgi, D3d9 })
            {
                var id = provider;
                EnableTraceEx2(session, ref id, EnableControl, InformationLevel, ulong.MaxValue, 0, 0, IntPtr.Zero);
            }
            logfile = Marshal.AllocHGlobal(LogfileSize);
            Marshal.Copy(new byte[LogfileSize], 0, logfile, LogfileSize);
            loggerName = Marshal.StringToHGlobalUni(SessionName);
            Marshal.WriteIntPtr(logfile, LogfileLoggerName, loggerName);
            Marshal.WriteInt32(logfile, LogfileProcessTraceMode, RealTimeProcessing | EventRecordProcessing);
            Marshal.WriteIntPtr(logfile, LogfileRecordCallback, Marshal.GetFunctionPointerForDelegate(callback));
            trace = OpenTraceW(logfile);
            if (trace == InvalidTrace)
            {
                Log.Write("frame times: OpenTrace failed with " + Marshal.GetLastWin32Error());
                WithProperties(properties => ControlTraceW(session, null, properties, StopControl));
                Release();
                Status = FrameStatus.Failed;
                return;
            }
            var handle = trace;
            reader = new Thread(() => ProcessTrace(new[] { handle }, 1, IntPtr.Zero, IntPtr.Zero)) { IsBackground = true, Name = "Frame times" };
            reader.Start();
            Status = FrameStatus.Running;
        }

        public void Stop()
        {
            if (Status != FrameStatus.Running)
            {
                Status = FrameStatus.Off;
                return;
            }
            WithProperties(properties => ControlTraceW(session, null, properties, StopControl));
            CloseTrace(trace);
            reader.Join(TimeSpan.FromSeconds(2));
            Release();
            lock (gate) presents.Clear();
            Status = FrameStatus.Off;
        }

        void Release()
        {
            Marshal.FreeHGlobal(logfile);
            Marshal.FreeHGlobal(loggerName);
            logfile = loggerName = IntPtr.Zero;
        }

        void OnRecord(IntPtr record)
        {
            var id = (ushort)Marshal.ReadInt16(record, RecordEventId);
            var provider = (Guid)Marshal.PtrToStructure(record + RecordProviderId, typeof(Guid));
            if (!(provider == Dxgi && (id == DxgiPresentStart || id == DxgiOverlayPresentStart)) && !(provider == D3d9 && id == D3d9PresentStart)) return;
            Add(Marshal.ReadInt32(record, RecordProcessId), Marshal.ReadInt64(record, RecordTimeStamp));
        }

        public void Add(int processId, long time)
        {
            lock (gate)
            {
                if (!presents.TryGetValue(processId, out var times)) presents[processId] = times = new Queue<long>();
                times.Enqueue(time);
                while (time - times.Peek() > Window) times.Dequeue();
            }
        }

        static double Percentile(List<double> sorted, double share) => sorted[Math.Min(sorted.Count - 1, (int)Math.Ceiling(share * sorted.Count) - 1)];

        public FrameReading Read() => Read(Foreground(out var title), title, DateTime.UtcNow.ToFileTimeUtc());

        public FrameReading Read(int processId, string app, long now)
        {
            long[] times;
            lock (gate)
            {
                foreach (var gone in presents.Where(pair => now - pair.Value.Last() > Window).Select(pair => pair.Key).ToList()) presents.Remove(gone);
                times = presents.TryGetValue(processId, out var found) ? found.ToArray() : new long[0];
            }
            var reading = new FrameReading { App = app };
            if (times.Length < 3 || now - times[times.Length - 1] > Stale) return reading;
            var gaps = new List<double>();
            var recent = new List<double>();
            for (var i = 1; i < times.Length; i++)
            {
                var gap = (times[i] - times[i - 1]) / (double)TimeSpan.TicksPerMillisecond;
                gaps.Add(gap);
                if (times[times.Length - 1] - times[i] < Recent) recent.Add(gap);
            }
            reading.FrameMs = recent.Average();
            reading.Fps = 1000 / reading.FrameMs;
            gaps.Sort();
            reading.LowOne = 1000 / Percentile(gaps, 0.99);
            reading.LowTenth = 1000 / Percentile(gaps, 0.999);
            return reading;
        }

        static int Foreground(out string title)
        {
            var window = GetForegroundWindow();
            GetWindowThreadProcessId(window, out var processId);
            var text = new StringBuilder(256);
            GetWindowTextW(window, text, text.Capacity);
            title = text.ToString().Trim();
            return (int)processId;
        }
    }
}
