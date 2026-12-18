using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Stagehand
{
    sealed class DriveSpace
    {
        public string Name = "";
        public double UsedGb, TotalGb;
    }

    sealed class DriveReading
    {
        public List<DriveSpace> Drives = new List<DriveSpace>();
        public double? ReadMBps, WriteMBps;
    }

    sealed class DriveMonitor
    {
        public const int MaxDrives = 4;
        const double Gb = 1073741824.0, Mb = 1048576.0;
        PerformanceCounter reads, writes;
        bool speedUnavailable;

        public DriveReading Read()
        {
            var reading = new DriveReading
            {
                Drives = DriveInfo.GetDrives().Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady).Take(MaxDrives)
                    .Select(drive => new DriveSpace { Name = drive.Name.TrimEnd('\\'), TotalGb = drive.TotalSize / Gb, UsedGb = (drive.TotalSize - drive.TotalFreeSpace) / Gb }).ToList()
            };
            if (speedUnavailable) return reading;
            try
            {
                if (reads == null)
                {
                    reads = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total");
                    writes = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total");
                }
                reading.ReadMBps = reads.NextValue() / Mb;
                reading.WriteMBps = writes.NextValue() / Mb;
            }
            catch (InvalidOperationException error)
            {
                Log.Write("drive speed: " + error.Message);
                speedUnavailable = true;
            }
            return reading;
        }
    }
}
