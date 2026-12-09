using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace Stagehand
{
    sealed class CaseLighting
    {
        static readonly string SnapshotPath = Path.Combine(Log.DataDir, "lighting-before-stagehand.json");
        static readonly string RestorePath = Path.Combine(Log.DataDir, "lighting-restore.json");
        static readonly Color HeatBright = Color.FromRgb(255, 0, 0), HeatDim = Color.FromRgb(60, 0, 0);
        readonly Func<CaseSwitches> switches;
        Color? shown;
        Color? colour;
        bool pulse, breath, stopping, showWhite;
        Task pump = Task.CompletedTask;
        public volatile bool Syncing;

        public CaseLighting(Func<CaseSwitches> switches)
        {
            this.switches = switches;
        }

        public static string Snapshot() => File.Exists(SnapshotPath) ? File.ReadAllText(SnapshotPath, Encoding.UTF8) : null;

        public static void ForgetSnapshot() => File.Delete(SnapshotPath);

        public static string TakeSnapshot()
        {
            var snapshot = Snapshot();
            if (snapshot != null) return snapshot;
            snapshot = LastGoodLighting(LightingProfiles.Load().Active) ?? throw new InvalidOperationException("L-Connect has no saved lighting");
            Directory.CreateDirectory(Log.DataDir);
            File.WriteAllText(SnapshotPath, snapshot, Encoding.UTF8);
            return snapshot;
        }

        public bool Overriding => Target() != null;

        public Task Reapply()
        {
            shown = null;
            return Refresh();
        }

        public void SetOverride(Color? solid, bool pulsing)
        {
            if (colour == solid && pulse == pulsing) return;
            colour = solid;
            pulse = pulsing;
            Refresh();
        }

        public void FollowWhite(Settings settings)
        {
            string Correction() => new JavaScriptSerializer().Serialize(new object[] { settings.CalibrateWhite, settings.CaseWhite });
            var applied = Correction();
            settings.Changed += async () =>
            {
                var preview = settings.WhitePreview == "Case";
                var correction = Correction();
                if (preview == showWhite && correction == applied) return;
                var corrected = correction != applied;
                showWhite = preview;
                applied = correction;
                try
                {
                    if (Overriding || !corrected) await Reapply();
                    else if (LightingProfiles.Load().Active is LightingProfile active) await LightingProfiles.ApplyProfileAsync(active.Id);
                }
                catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException)
                {
                    Log.Write("case white: " + error.Message);
                }
            };
        }

        public Task Refresh()
        {
            if (Syncing) return Task.CompletedTask;
            if (pump.IsCompleted) pump = Pump();
            return pump;
        }

        public Task StopAsync()
        {
            stopping = true;
            return Refresh();
        }

        public async Task RestoreAfterStartupAsync(bool evenIfReady = false)
        {
            var lighting = LastGoodLighting(LightingProfiles.Load().Active);
            if (lighting == null) return;
            var devices = LConnect.OpenRgbIds(lighting);
            if (devices.Count == 0 || !evenIfReady && await DevicesReady(devices)) return;
            var ready = false;
            for (var attempt = 0; attempt < 120 && !(ready = await DevicesReady(devices)); attempt++) await Task.Delay(5000);
            if (!ready) return;
            await Task.Delay(5000);
            if (switches().LightsOff || Target() != null || Snapshot() != null) return;
            lighting = LastGoodLighting(LightingProfiles.Load().Active) ?? lighting;
            try
            {
                await LightingProfiles.RestoreAsync(lighting);
                Log.Write("case lighting: restored");
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException)
            {
                Log.Write("case lighting restore: " + error.Message);
            }
        }

        public static async Task<bool> DevicesReady(HashSet<string> devices)
        {
            try
            {
                return (await LConnect.OpenRgbDeviceIds()).IsSupersetOf(devices);
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is ArgumentException)
            {
                return false;
            }
        }

        static string LastGoodLighting(LightingProfile active)
        {
            if (active != null) return LightingPayload.Baseline(active);
            var saved = LConnect.SavedLighting();
            if (saved != null && LConnect.OpenRgbIds(saved).Count > 0)
            {
                Directory.CreateDirectory(Log.DataDir);
                File.WriteAllText(RestorePath, saved, Encoding.UTF8);
                return saved;
            }
            return File.Exists(RestorePath) ? File.ReadAllText(RestorePath, Encoding.UTF8) : null;
        }

        Color? Target()
        {
            if (stopping) return null;
            if (pulse) return HeatBright;
            return colour ?? (showWhite ? Colors.White : (Color?)null);
        }

        async Task Pump()
        {
            try
            {
                while (true)
                {
                    if (switches().LightsOff)
                    {
                        shown = null;
                        return;
                    }
                    var target = Target();
                    if (target == null)
                    {
                        var before = Snapshot();
                        if (before == null) return;
                        await LightingProfiles.RestoreAsync(before);
                        ForgetSnapshot();
                        shown = null;
                        continue;
                    }
                    TakeSnapshot();
                    if (pulse)
                    {
                        breath = !breath;
                        await Show(breath ? HeatBright : HeatDim);
                        shown = null;
                        await Task.Delay(700);
                        continue;
                    }
                    if (shown == target) return;
                    await (colour == null ? LightingProfiles.ShowWhiteAsync() : Show(target.Value));
                    shown = target;
                }
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is IOException || error is InvalidOperationException)
            {
                Log.Write("case lighting: " + error.Message);
            }
        }

        static Task Show(Color colour) => LConnect.Post(LConnect.SetLighting, LConnect.Solid(Snapshot(), colour, new HashSet<string>()));
    }
}
