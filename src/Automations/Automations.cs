using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Stagehand
{
    sealed class Automations
    {
        [StructLayout(LayoutKind.Sequential)] struct LastInput { public uint Size, Time; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);

        const double RetrySeconds = 20, ProcessScanSeconds = 3, AgentScanSeconds = 5, VolumeTolerance = 0.02;
        readonly Settings settings;
        readonly LyricsWindow window;
        readonly Gaming gaming;
        readonly CaseLighting lighting;
        readonly KeyboardLights keyboard;
        readonly MicLights mic;
        readonly RuleEvaluator evaluator = new RuleEvaluator();
        readonly TriggerState state = new TriggerState();
        AutomationRules rules = AutomationRules.Load();
        readonly RuleSwitch lights = new RuleSwitch(), screens = new RuleSwitch();
        readonly LookTracker look = new LookTracker();
        readonly AgentMonitor agents = new AgentMonitor(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
        bool busy, locked;
        DateTime retryAt = DateTime.MinValue, processesScannedAt = DateTime.MinValue, agentsScannedAt = DateTime.MinValue;
        string publishedKey = "", volumeApp;
        double volumeBefore, volumeSet;

        public Automations(Settings settings, LyricsWindow window, Gaming gaming, CaseLighting lighting, KeyboardLights keyboard, MicLights mic)
        {
            this.settings = settings;
            this.window = window;
            this.gaming = gaming;
            this.lighting = lighting;
            this.keyboard = keyboard;
            this.mic = mic;
            var switches = CaseSwitches.Load();
            lights.Owned = switches.LightsOffByRule;
            screens.Owned = switches.ScreensOffByRule;
            new AutomationState().Save();
            Settings.WatchDataFile(AutomationRules.FileName, window.Dispatcher, () => rules = AutomationRules.Load());
            SystemEvents.SessionSwitch += (s, e) =>
            {
                if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
                else if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false;
            };
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            tick.Tick += async (s, e) => await Tick();
            tick.Start();
        }

        public static List<string> RunningApps()
        {
            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var process in Process.GetProcesses())
                using (process)
                {
                    try
                    {
                        if (process.MainWindowHandle != IntPtr.Zero) names.Add(process.ProcessName);
                    }
                    catch (InvalidOperationException)
                    {
                        continue;
                    }
                }
            return names.ToList();
        }

        public void Stop()
        {
            keyboard.Override = null;
            mic.Override = null;
            new AutomationState().Save();
        }

        bool Uses(string trigger) => rules.Rules.Any(rule => rule.Enabled && rule.Triggers.Any(candidate => candidate.Type == trigger));

        TriggerState Sample()
        {
            state.Time = DateTime.Now.TimeOfDay;
            state.Locked = locked;
            state.MusicPlaying = window.Player.IsPlaying;
            var input = new LastInput { Size = (uint)Marshal.SizeOf(typeof(LastInput)) };
            GetLastInputInfo(ref input);
            state.IdleMinutes = ((uint)Environment.TickCount - input.Time) / 60000.0;
            gaming.Sample(Uses(TriggerTypes.Game), Uses(TriggerTypes.GpuHot));
            state.Game = gaming.GameRunning;
            state.GpuTemperature = gaming.GpuTemperature;
            state.Focused = Uses(TriggerTypes.AppFocused) ? Gaming.ForegroundProcess() ?? "" : "";
            if (Uses(TriggerTypes.AppRunning) && (DateTime.UtcNow - processesScannedAt).TotalSeconds >= ProcessScanSeconds)
            {
                processesScannedAt = DateTime.UtcNow;
                state.Running = new HashSet<string>(Process.GetProcesses().Select(process =>
                {
                    using (process) return process.ProcessName;
                }), StringComparer.OrdinalIgnoreCase);
            }
            return state;
        }

        async Task Tick()
        {
            if (busy) return;
            busy = true;
            try
            {
                await ScanAgents();
                var decision = evaluator.Evaluate(rules.Rules, Sample(), DateTime.UtcNow);
                Publish(decision);
                var scene = decision.Scene != "" || !IsTheme(decision.Look) ? decision.Scene : LightingProfiles.Load().Themes.FirstOrDefault(theme => theme.Id == LookId(decision.Look) && theme.ChangesCaseScreen && theme.Screen == "Stagehand")?.Scene ?? "";
                window.SetRuleScene(settings.Scenes.Any(candidate => candidate.Id == scene) ? scene : "");
                lighting.SetOverride(decision.Light == LightOverride.Colour ? (Color)ColorConverter.ConvertFromString(decision.Colour) : (Color?)null, decision.Light == LightOverride.Pulse);
                SyncVolume(decision.Volume);
                keyboard.Override = decision.Keyboard?.Over(settings.KeyboardLight);
                mic.Override = decision.Mic?.Over(settings.MicLight);
                if (DateTime.UtcNow < retryAt) return;
                await SyncSwitches(decision.Light == LightOverride.Off, decision.ScreensOff);
                await SyncLook(decision.Look);
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException || error is IOException)
            {
                Log.Write("automations: " + error.Message);
                retryAt = DateTime.UtcNow.AddSeconds(RetrySeconds);
            }
            finally
            {
                busy = false;
            }
        }

        async Task ScanAgents()
        {
            if (!Uses(TriggerTypes.AgentWorking) && !Uses(TriggerTypes.AgentWaiting))
            {
                state.AgentWorking = state.AgentWaiting = false;
                return;
            }
            if ((DateTime.UtcNow - agentsScannedAt).TotalSeconds < AgentScanSeconds) return;
            agentsScannedAt = DateTime.UtcNow;
            var sessions = await Task.Run(() => agents.Read(true, true, int.MaxValue));
            state.AgentWorking = sessions.Any(session => !session.Waiting);
            state.AgentWaiting = sessions.Any(session => session.Waiting);
        }

        void Publish(RuleDecision decision)
        {
            var key = string.Join(",", decision.Active) + "|" + string.Join(",", decision.Covered);
            if (key == publishedKey) return;
            new AutomationState { Active = decision.Active, Covered = decision.Covered }.Save();
            publishedKey = key;
            Log.Write("automations active: " + string.Join(", ", rules.Rules.Where(rule => decision.Active.Contains(rule.Id)).Select(rule => rule.Name)));
        }

        async Task SyncSwitches(bool lightsOff, bool screensOff)
        {
            if (!lightsOff && !screensOff && lights.Resting && screens.Resting) return;
            var switches = CaseSwitches.Load();
            switch (lights.Next(lightsOff, switches.LightsOff))
            {
                case SwitchStep.TurnOff:
                    await switches.SetLightsOffAsync(true, settings.LightsExcluded);
                    lights.Owned = true;
                    break;
                case SwitchStep.TurnOn:
                    await switches.SetLightsOffAsync(false, settings.LightsExcluded);
                    lights.Owned = false;
                    break;
            }
            switch (screens.Next(screensOff, switches.ScreensOff))
            {
                case SwitchStep.TurnOff:
                    await switches.SetScreensOffAsync(true, settings.ScreensExcluded);
                    screens.Owned = true;
                    break;
                case SwitchStep.TurnOn:
                    await switches.SetScreensOffAsync(false, settings.ScreensExcluded);
                    screens.Owned = false;
                    break;
            }
            if (switches.LightsOffByRule == lights.Owned && switches.ScreensOffByRule == screens.Owned) return;
            switches.LightsOffByRule = lights.Owned;
            switches.ScreensOffByRule = screens.Owned;
            switches.Save();
        }

        static bool IsTheme(string look) => look.StartsWith(ActionTypes.Theme + ":", StringComparison.Ordinal);

        static string LookId(string look) => look.Substring(look.IndexOf(':') + 1);

        static string LookIfExists(LightingProfiles library, string look) =>
            (IsTheme(look) ? library.Themes.Any(theme => theme.Id == LookId(look)) : library.Profiles.Any(profile => profile.Id == LookId(look))) ? look : "";

        async Task SyncLook(string wanted)
        {
            if (wanted == "" && look.Idle) return;
            var library = LightingProfiles.Load();
            if (wanted != "") wanted = LookIfExists(library, wanted);
            switch (look.Next(wanted, library.ActiveTheme, library.ActiveProfile, DateTime.UtcNow))
            {
                case LookStep.Restore:
                    if (look.ThemeTouched && library.Themes.Any(theme => theme.Id == look.BaseTheme))
                    {
                        await LightingProfiles.ApplyThemeAsync(look.BaseTheme, step => { });
                        look.Hold(DateTime.UtcNow);
                    }
                    var restored = LightingProfiles.Load();
                    if (restored.ActiveProfile != look.BaseProfile && restored.Profiles.Any(profile => profile.Id == look.BaseProfile)) await LightingProfiles.ApplyProfileAsync(look.BaseProfile);
                    look.Set("", "", "");
                    break;
                case LookStep.Apply:
                    if (IsTheme(wanted))
                    {
                        await LightingProfiles.ApplyThemeAsync(LookId(wanted), step => { });
                        look.Hold(DateTime.UtcNow);
                    }
                    else await LightingProfiles.ApplyProfileAsync(LookId(wanted));
                    var applied = LightingProfiles.Load();
                    look.Set(wanted, applied.ActiveTheme, applied.ActiveProfile);
                    break;
            }
        }

        void SyncVolume(int? wanted)
        {
            var app = window.Player.AppId;
            if (volumeApp != null && (wanted == null || app != volumeApp || wanted / 100.0 != volumeSet))
            {
                if (Math.Abs((AppVolume.Get(volumeApp) ?? volumeSet) - volumeSet) < VolumeTolerance) AppVolume.Set(volumeApp, volumeBefore);
                volumeApp = null;
            }
            if (wanted == null || volumeApp != null || app == null) return;
            var before = AppVolume.Get(app);
            if (before == null) return;
            volumeBefore = before.Value;
            volumeSet = wanted.Value / 100.0;
            AppVolume.Set(app, volumeSet);
            volumeApp = app;
        }
    }
}
