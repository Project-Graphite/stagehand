using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Media;

namespace Stagehand
{
    sealed class MicLight
    {
        public string Mode = "Off";
        public string Colour = "#FFFFFF";
        public int Brightness = 100;
        public bool OffWithCase = true;
        public bool FollowGlitch = true;
        public bool FollowMusic = true;
        public int Warmth = 0;
        public int Red = 100;
        public int Green = 100;
        public int Blue = 100;
    }

    sealed class MicLights
    {
        const double KeepAliveSeconds = 0.25;
        const double MaxLevel = 0.6;
        readonly Settings settings;
        readonly CaseFollower follower;
        FifineMic device;
        DateTime searchAt = DateTime.MinValue;
        volatile bool stopped, reconnect;

        public volatile MicLight Override;

        public MicLights(Settings settings, CaseFollower follower)
        {
            this.settings = settings;
            this.follower = follower;
            new Thread(Run) { IsBackground = true, Name = "mic lights" }.Start();
        }

        void Run()
        {
            var clock = Stopwatch.StartNew();
            Color[] sent = null;
            var sentAt = 0.0;
            while (!stopped)
            {
                try
                {
                    var light = Override ?? settings.MicLight;
                    var showWhite = settings.WhitePreview == "Mic";
                    var active = light.Mode != "Off" || showWhite;
                    Thread.Sleep(active ? 33 : 500);
                    if (stopped) break;
                    if (reconnect)
                    {
                        reconnect = false;
                        Forget();
                        searchAt = DateTime.MinValue;
                    }
                    if (!active || !Connect())
                    {
                        if (!active) Forget();
                        sent = null;
                        continue;
                    }
                    var now = clock.Elapsed.TotalSeconds;
                    var colours = Frame(light, now, showWhite);
                    if (sent != null && colours.SequenceEqual(sent) && now - sentAt < KeepAliveSeconds) continue;
                    device.ShowLights(colours);
                    sent = colours;
                    sentAt = now;
                }
                catch (Exception error)
                {
                    Log.Write("microphone lights: " + error);
                    Forget();
                    sent = null;
                    Thread.Sleep(5000);
                }
            }
            Forget();
        }

        public void Stop() => stopped = true;

        public void Reconnect() => reconnect = true;

        bool Connect()
        {
            if (device != null) return true;
            if (DateTime.UtcNow < searchAt) return false;
            searchAt = DateTime.UtcNow.AddSeconds(15);
            device = FifineMic.Find();
            if (device?.HasLights == false) Forget();
            return device != null;
        }

        void Forget()
        {
            device?.Dispose();
            device = null;
        }

        Color[] Frame(MicLight light, double now, bool showWhite)
        {
            if (!showWhite && light.OffWithCase && follower.LightsOff) return CaseFollower.Solid(Colors.Black, FifineMic.Leds);
            var chosen = showWhite ? Colors.White : Graphite.ParseColor(light.Colour, Colors.White);
            var colours = !showWhite && light.Mode == "Case" ? follower.Frame(FifineMic.Leds, now, light.FollowGlitch, light.FollowMusic, chosen) : CaseFollower.Solid(chosen, FifineMic.Leds);
            var gains = new DeviceLighting { Red = light.Red, Green = light.Green, Blue = light.Blue };
            return colours.Select(colour => CaseFollower.Scale(LightLoop.CorrectWhite(gains, colour, light.Warmth), light.Brightness / 100.0 * MaxLevel)).ToArray();
        }
    }
}
