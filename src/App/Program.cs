using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Stagehand
{
    static class Program
    {
        const string AgentMutexName = "Stagehand.Agent";
        const string AppMutexName = "Stagehand.App";
        const string QuitEventName = "Stagehand.Quit";
        const string ShowSettingsEventName = "Stagehand.ShowSettings";

        [STAThread]
        static void Main(string[] args)
        {
            WebRuntime.ResolveAssemblies();
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Write("unhandled: " + e.ExceptionObject);
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Log.Write("unobserved task: " + e.Exception);
                e.SetObserved();
            };
            if (args.Contains("--install")) Installer.Install(args.Contains("--startup") || StartupShortcut.Exists);
            else if (args.Contains("--uninstall")) RunUninstall(args.Contains("--quiet"));
            else if (args.Contains("--agent")) RunAgent();
            else if (Installer.IsSetup(ExePath)) new Application().Run(new SetupWindow());
            else RunApp();
        }

        public static string ExePath => Process.GetCurrentProcess().MainModule.FileName;

        public static bool AgentRunning => Held(AgentMutexName);

        static bool Held(string mutexName)
        {
            if (!Mutex.TryOpenExisting(mutexName, out var existing)) return false;
            existing.Dispose();
            return true;
        }

        static void RunUninstall(bool quiet)
        {
            if (!quiet && MessageBox.Show("Uninstall Stagehand?\n\nYour settings stay in" + Log.DataDir + ".", "Stagehand", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
            Installer.Uninstall();
        }

        public static void StartAgent()
        {
            var agent = AgentRunning
                ? AgentProcess()
                : Process.Start(new ProcessStartInfo(ExePath, "--agent") { UseShellExecute = false });
            if (agent == null) return;
            agent.EnableRaisingEvents = true;
            agent.Exited += (s, e) =>
            {
                if (agent.ExitCode == 0 || agent.ExitTime - agent.StartTime < TimeSpan.FromSeconds(10)) return;
                Log.Write("agent exited with code " + agent.ExitCode + ", starting it again");
                StartAgent();
            };
        }

        public static Process AgentProcess()
        {
            var self = Process.GetCurrentProcess().Id;
            return AgentRunning ? Process.GetProcessesByName("Stagehand").FirstOrDefault(process => process.Id != self) : null;
        }

        public static void StopAgent()
        {
            if (EventWaitHandle.TryOpenExisting(QuitEventName, out var quit)) using (quit) quit.Set();
        }

        static void OpenSettings() => Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = false });

        static void RunApp()
        {
            using (var single = new Mutex(true, AppMutexName, out var first))
            {
                if (!first)
                {
                    if (EventWaitHandle.TryOpenExisting(ShowSettingsEventName, out var show)) using (show) show.Set();
                    return;
                }
                StartAgent();
                var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
                app.DispatcherUnhandledException += (s, e) => Log.Write("app unhandled: " + e.Exception);
                AutomationRules.Load();
                var window = new SettingsWindow(Settings.Load());
                WatchSignal(new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName),
                    () => app.Dispatcher.BeginInvoke(new Action(() => { window.Activate(); window.WindowState = WindowState.Normal; })));
                app.Run(window);
            }
        }

        static void RunAgent()
        {
            using (var single = new Mutex(true, AgentMutexName, out var first))
            {
                if (!first) return;
                AgentRestart.Register();
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += (s, e) => { Log.Write("agent unhandled: " + e.Exception); e.Handled = true; };
                var settings = Settings.Load();
                settings.WatchFile(app.Dispatcher);
                LivePreview.Attach(settings, app.Dispatcher);
                var window = new LyricsWindow(settings);
                var wallpaper = new CaseWallpaper();

                Action place = () =>
                {
                    var screen = ScreenPlacement.FindLyricsScreen();
                    if (screen == null)
                    {
                        window.Hide();
                        return;
                    }
                    if (!window.IsVisible) window.Show();
                    ScreenPlacement.PlaceOn(new WindowInteropHelper(window).Handle, screen.Bounds);
                    wallpaper.Sync(screen, window.Wallpaper);
                };
                window.WallpaperChanged += () => wallpaper.Sync(ScreenPlacement.FindLyricsScreen(), window.Wallpaper);
                SystemEvents.DisplaySettingsChanged += (s, e) => window.Dispatcher.BeginInvoke(place);
                settings.Changed += place;
                window.SourceInitialized += (s, e) => place();
                var screenNow = ScreenPlacement.FindLyricsScreen();
                if (screenNow != null)
                {
                    window.Left = screenNow.Bounds.X;
                    window.Top = screenNow.Bounds.Y;
                    window.Show();
                }
                else new WindowInteropHelper(window).EnsureHandle();
                ScreenPlacement.StartScreenGuard();

                var switches = CaseSwitches.Load();
                var lighting = new CaseLighting(() => switches);
                settings.Changed += () => lighting.Refresh();
                lighting.FollowWhite(settings);
                window.SetBlackout(switches.BlacksOutCaseScreen);
                MusicSync music = null;
                GlitchSync glitch = null;
                AmbientSync ambient = null;
                Settings.WatchDataFile(CaseSwitches.FileName, app.Dispatcher, () =>
                {
                    switches = CaseSwitches.Load();
                    window.SetBlackout(switches.BlacksOutCaseScreen);
                    lighting.Refresh();
                    music?.Check();
                    ambient?.Check();
                    glitch?.Check();
                });
                lighting.Refresh();
                _ = lighting.RestoreAfterStartupAsync();
                new Routines(settings, window);
                new MicControl(settings, app.Dispatcher);
                new VolumeGuard(settings);
                SpotifyLyrics.Listen(lyrics => window.Dispatcher.BeginInvoke(new Action(() => window.SetSpotifyLyrics(lyrics))));
                _ = Task.Run(() => Spicetify.KeepPatchedAsync(settings));
                glitch =new GlitchSync(lighting, () => switches, () => music.Wanted || ambient.Wanted);
                ambient = new AmbientSync(settings, lighting, () => switches, () => music.Wanted, glitch);
                music = new MusicSync(settings, window, lighting, () => switches, glitch, () => ambient.Stop());
                var profileColour = LightingProfiles.PrimaryColour(LightingProfiles.Load().Active);
                window.FollowLighting(() => switches.LightsOff ? null : music.Lights?.Shade ?? profileColour, () => glitch.Moment, () => music.Lights);
                var follower = new CaseFollower(() => switches.LightsOff, () => glitch.Moment, () => music.Lights, () => ambient.Lights);
                var micLights = new MicLights(settings, follower);
                var keyboardLights = new KeyboardLights(settings, follower);
                var automations = new Automations(settings, window, new Gaming(window), lighting, keyboardLights, micLights);
                Action reloadProfile = () =>
                {
                    lighting.Reapply();
                    _ = music.Stop();
                    _ = ambient.Stop();
                    glitch.Reload();
                    follower.Reload();
                    profileColour = LightingProfiles.PrimaryColour(LightingProfiles.Load().Active);
                };
                Settings.WatchDataFile(LightingProfiles.FileName, app.Dispatcher, reloadProfile);
                new Recovery(app.Dispatcher, () =>
                {
                    keyboardLights.Reconnect();
                    micLights.Reconnect();
                    reloadProfile();
                    return lighting.RestoreAfterStartupAsync(true);
                });
                var keepScreensOff = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
                keepScreensOff.Tick += async (s, e) =>
                {
                    if (!switches.ScreensOff) return;
                    try
                    {
                        await switches.ApplyScreensOffAsync();
                    }
                    catch (Exception error) when (error is System.Net.Http.HttpRequestException || error is System.Threading.Tasks.TaskCanceledException || error is InvalidOperationException)
                    {
                        Log.Write("screens off: " + error.Message);
                    }
                };
                keepScreensOff.Start();

                Action exit = async () =>
                {
                    automations.Stop();
                    keyboardLights.Stop();
                    micLights.Stop();
                    wallpaper.Sync(null, "");
                    await music.Stop();
                    await ambient.Stop();
                    await glitch.Stop();
                    await lighting.StopAsync();
                    window.FadeOutAndExit(app);
                };
                WatchSignal(new EventWaitHandle(false, EventResetMode.AutoReset, QuitEventName), () => app.Dispatcher.BeginInvoke(exit));

                using (var tray = new System.Windows.Forms.NotifyIcon
                {
                    Icon = System.Drawing.Icon.ExtractAssociatedIcon(ExePath),
                    Text = "Stagehand",
                    Visible = settings.ShowTrayIcon,
                    ContextMenu = new System.Windows.Forms.ContextMenu(new[]
                    {
                        new System.Windows.Forms.MenuItem("Open Stagehand", (s, e) => OpenSettings()),
                        new System.Windows.Forms.MenuItem("-"),
                        new System.Windows.Forms.MenuItem("Quit", (s, e) => exit())
                    })
                })
                {
                    settings.Changed += () => tray.Visible = settings.ShowTrayIcon;
                    tray.DoubleClick += (s, e) => OpenSettings();
                    app.Run();
                }
            }
        }

        static void WatchSignal(EventWaitHandle signal, Action onSignal)
        {
            new Thread(() => { while (true) { signal.WaitOne(); onSignal(); } }) { IsBackground = true, Name = "signal" }.Start();
        }
    }
}
