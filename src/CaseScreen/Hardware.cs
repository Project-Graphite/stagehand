using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Stagehand
{
    sealed class HardwareReading
    {
        public string GpuName;
        public double? GpuTemperature;
        public double? GpuLoad;
        public double? GpuPowerWatts;
        public double? GpuFanPercent;
        public double? VramUsedGb;
        public double? VramTotalGb;
        public string CpuName;
        public double? CpuLoad;
        public double? CpuClockGhz;
        public double RamUsedGb;
        public double RamTotalGb;
    }

    sealed class HardwareMonitor
    {
        [StructLayout(LayoutKind.Sequential)] struct Utilization { public uint Gpu, Memory; }
        [StructLayout(LayoutKind.Sequential)] struct Memory { public ulong Total, Free, Used; }
        [StructLayout(LayoutKind.Sequential)]
        struct MemoryStatus
        {
            public uint Length, MemoryLoad;
            public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
        }

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlInit_v2();
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetName(IntPtr device, StringBuilder name, uint length);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetTemperature(IntPtr device, int sensor, out uint celsius);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Utilization rates);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out Memory memory);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint milliwatts);
        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)] static extern int nvmlDeviceGetFanSpeed(IntPtr device, out uint percent);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        const double Gb = 1073741824.0;
        static readonly RegistryKey Processor = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        static readonly string CpuName = Tidy(Processor?.GetValue("ProcessorNameString") as string);
        static readonly double BaseMhz = Convert.ToDouble(Processor?.GetValue("~MHz") ?? 0);
        IntPtr gpu;
        string gpuName;
        PerformanceCounter cpuLoad, cpuPerformance;
        bool cpuUnavailable;

        public HardwareMonitor()
        {
            try
            {
                var name = new StringBuilder(96);
                if (nvmlInit_v2() == 0 && nvmlDeviceGetHandleByIndex_v2(0, out gpu) == 0 && nvmlDeviceGetName(gpu, name, (uint)name.Capacity) == 0)
                    gpuName = name.ToString().Replace("NVIDIA ", "").Replace("GeForce ", "");
                else gpu = IntPtr.Zero;
            }
            catch (DllNotFoundException)
            {
                gpu = IntPtr.Zero;
            }
        }

        static string Tidy(string name) => name == null ? null
            : Regex.Replace(Regex.Replace(name, @"\((R|TM)\)|\b(CPU|Processor)\b|\d+-Core|@.*$", ""), @"\s+", " ").Trim();

        public bool HasGpu => gpu != IntPtr.Zero;

        public string GpuName => gpuName;

        public double? GpuTemperature() => HasGpu && nvmlDeviceGetTemperature(gpu, 0, out var celsius) == 0 ? celsius : (double?)null;

        public HardwareReading Read()
        {
            var reading = new HardwareReading { GpuName = gpuName, GpuTemperature = GpuTemperature(), CpuName = CpuName };
            if (HasGpu)
            {
                if (nvmlDeviceGetUtilizationRates(gpu, out var rates) == 0) reading.GpuLoad = rates.Gpu;
                if (nvmlDeviceGetPowerUsage(gpu, out var milliwatts) == 0) reading.GpuPowerWatts = milliwatts / 1000.0;
                if (nvmlDeviceGetFanSpeed(gpu, out var fan) == 0) reading.GpuFanPercent = fan;
                if (nvmlDeviceGetMemoryInfo(gpu, out var memory) == 0)
                {
                    reading.VramUsedGb = memory.Used / Gb;
                    reading.VramTotalGb = memory.Total / Gb;
                }
            }
            if (!cpuUnavailable)
            {
                try
                {
                    if (cpuLoad == null)
                    {
                        cpuLoad = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total");
                        cpuPerformance = new PerformanceCounter("Processor Information", "% Processor Performance", "_Total");
                    }
                    reading.CpuLoad = Math.Min(100, cpuLoad.NextValue());
                    if (BaseMhz > 0) reading.CpuClockGhz = cpuPerformance.NextValue() * BaseMhz / 100000;
                }
                catch (InvalidOperationException error)
                {
                    Log.Write("cpu load: " + error.Message);
                    cpuUnavailable = true;
                }
            }
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf(typeof(MemoryStatus)) };
            if (GlobalMemoryStatusEx(ref status))
            {
                reading.RamTotalGb = status.TotalPhys / Gb;
                reading.RamUsedGb = (status.TotalPhys - status.AvailPhys) / Gb;
            }
            return reading;
        }
    }
}
