using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Threading;

namespace Stagehand
{
    static class LivePreview
    {
        const double LeaseSeconds = 3;
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static Settings settings;
        static Dispatcher dispatcher;
        static DispatcherTimer lease;
        static volatile bool active;

        public static bool Active => active;

        public static void Attach(Settings target, Dispatcher owner)
        {
            settings = target;
            dispatcher = owner;
            lease = new DispatcherTimer(TimeSpan.FromSeconds(LeaseSeconds), DispatcherPriority.Normal, (s, e) => Revert(), owner);
            lease.Stop();
            target.Changed += End;
        }

        public static void Apply(string body)
        {
            var patch = Json.Deserialize<Dictionary<string, object>>(body);
            dispatcher.BeginInvoke(new Action(() => Show(patch)));
        }

        static void Show(Dictionary<string, object> patch)
        {
            var shown = false;
            if (patch.TryGetValue("KeyboardLight", out var keyboard))
            {
                settings.KeyboardLight = Json.ConvertToType<KeyboardLight>(keyboard);
                shown = true;
            }
            if (patch.TryGetValue("MicLight", out var mic))
            {
                settings.MicLight = Json.ConvertToType<MicLight>(mic);
                shown = true;
            }
            if (patch.TryGetValue("MusicSyncBrightness", out var brightness))
            {
                settings.MusicSyncBrightness = Convert.ToDouble(brightness);
                shown = true;
            }
            if (!shown)
            {
                Revert();
                return;
            }
            active = true;
            lease.Stop();
            lease.Start();
        }

        static void End()
        {
            lease.Stop();
            active = false;
        }

        static void Revert()
        {
            lease.Stop();
            if (!active) return;
            active = false;
            settings.CopyFrom(Settings.Load());
        }
    }
}
