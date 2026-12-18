using System;

namespace Stagehand.Tests
{
    static class FrameTests
    {
        static void Add(string name, Action body) => Runner.Add("frames: " + name, body);

        const long Millisecond = TimeSpan.TicksPerMillisecond;

        static long Feed(FrameMonitor monitor, int processId, int frames, Func<int, double> gapMs)
        {
            var time = 1_000_000 * Millisecond;
            monitor.Add(processId, time);
            for (var i = 0; i < frames; i++)
            {
                time += (long)(gapMs(i) * Millisecond);
                monitor.Add(processId, time);
            }
            return time;
        }

        public static void Register()
        {
            Add("a steady 100 fps reads 100 fps, lows included", () =>
            {
                var monitor = new FrameMonitor();
                var end = Feed(monitor, 7, 2000, i => 10);
                var reading = monitor.Read(7, "Game", end);
                Check.Near(100, reading.Fps.Value, 0.01, "fps");
                Check.Near(10, reading.FrameMs.Value, 0.01, "frame time");
                Check.Near(100, reading.LowOne.Value, 0.01, "1% low");
                Check.Near(100, reading.LowTenth.Value, 0.01, "0.1% low");
                Check.Equal("Game", reading.App, "app");
            });

            Add("the lows come from the slowest frames", () =>
            {
                var monitor = new FrameMonitor();
                var end = Feed(monitor, 7, 2000, i => i % 100 == 0 ? 50 : i % 500 == 1 ? 100 : 10);
                var reading = monitor.Read(7, "Game", end);
                Check.Near(20, reading.LowOne.Value, 0.01, "1% low is 1 in 100 frames at 50 ms");
                Check.Near(10, reading.LowTenth.Value, 0.01, "0.1% low is 4 frames at 100 ms out of 2000");
            });

            Add("only the app in front counts, and a stopped app reads nothing", () =>
            {
                var monitor = new FrameMonitor();
                var end = Feed(monitor, 7, 200, i => 10);
                Check.True(monitor.Read(8, "Other", end).Fps == null, "another app has no frames");
                Check.True(monitor.Read(7, "Game", end + 3 * TimeSpan.TicksPerSecond).Fps == null, "no frames for three seconds");
            });
        }
    }
}
