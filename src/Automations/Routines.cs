using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Stagehand
{
    sealed class SleepTimer
    {
        public DateTime Until;
        public bool Lights;
        public bool Screens;

        public const string FileName = "sleep-timer.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static SleepTimer Load() => File.Exists(FilePath) ? DataFile.Read(FilePath, text => new JavaScriptSerializer().Deserialize<SleepTimer>(text)) : null;

        public void Save() => DataFile.Write(FilePath, new JavaScriptSerializer().Serialize(this));

        public static void Cancel() => File.Delete(FilePath);
    }

    static class Hotkeys
    {
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr window, int id);

        static readonly string[] ModifierNames = { "Ctrl", "Alt", "Shift", "Win" };
        static readonly ModifierKeys[] ModifierValues = { ModifierKeys.Control, ModifierKeys.Alt, ModifierKeys.Shift, ModifierKeys.Windows };

        public static string Format(ModifierKeys modifiers, Key key) =>
            string.Join("+", ModifierNames.Where((name, i) => modifiers.HasFlag(ModifierValues[i])).Concat(new[] { key.ToString() }));

        public static string Display(string hotkey) =>
            hotkey.Length == 0 ? "Not set" : string.Join(" + ", hotkey.Split('+').Select(part => Regex.IsMatch(part, @"^D\d$") ? part.Substring(1) : part));

        public static bool Register(IntPtr window, int id, string hotkey)
        {
            var parts = hotkey.Split('+');
            var modifiers = parts.Take(parts.Length - 1).Aggregate(ModifierKeys.None, (all, name) => all | ModifierValues[Array.IndexOf(ModifierNames, name)]);
            var key = (Key)Enum.Parse(typeof(Key), parts.Last());
            return RegisterHotKey(window, id, (uint)modifiers | 0x4000, (uint)KeyInterop.VirtualKeyFromKey(key));
        }
    }

    sealed class Routines
    {
        readonly Settings settings;
        readonly LyricsWindow window;
        readonly HwndSource messages = new HwndSource(0, 0, 0, 0, 0, "Stagehand shortcuts", IntPtr.Zero);
        SleepTimer sleep = SleepTimer.Load();
        string fadingApp;
        double? volumeBefore;
        bool ticking, switching;
        volatile bool dark;
        TaskCompletionSource<string> pressed;
        static Routines running;
        static readonly string[] Shortcuts = { "lights", "screens", "everything" };

        public Routines(Settings settings, LyricsWindow window)
        {
            this.settings = settings;
            this.window = window;
            running = this;
            Settings.WatchDataFile(SleepTimer.FileName, window.Dispatcher, () =>
            {
                sleep = SleepTimer.Load();
                if (sleep == null) EndFade();
            });
            messages.AddHook(OnMessage);
            settings.Changed += RegisterHotkeys;
            RegisterHotkeys();
            var tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            tick.Tick += async (s, e) => await Tick();
            tick.Start();
        }

        async Task Tick()
        {
            if (ticking) return;
            ticking = true;
            try
            {
                if (sleep != null) await SleepTick();
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException || error is IOException)
            {
                Log.Write("routines: " + error.Message);
            }
            finally
            {
                ticking = false;
            }
        }

        async Task SleepTick()
        {
            var left = (sleep.Until - DateTime.UtcNow).TotalSeconds;
            var player = window.Player;
            if (left > settings.SleepFadeSeconds) return;
            if (left > 0)
            {
                if (volumeBefore == null && player.AppId != null)
                {
                    fadingApp = player.AppId;
                    volumeBefore = AppVolume.Get(fadingApp);
                }
                if (volumeBefore != null) AppVolume.Set(fadingApp, volumeBefore.Value * left / settings.SleepFadeSeconds);
                return;
            }
            var ending = sleep;
            if (player.IsPlaying) player.Pause();
            await Task.Delay(1500);
            EndFade();
            SleepTimer.Cancel();
            sleep = null;
            if (ending.Lights) await CaseSwitches.Load().SetLightsOffAsync(true, settings.LightsExcluded);
            if (ending.Screens) await CaseSwitches.Load().SetScreensOffAsync(true, settings.ScreensExcluded);
        }

        void EndFade()
        {
            if (volumeBefore != null) AppVolume.Set(fadingApp, volumeBefore.Value);
            volumeBefore = null;
        }

        void RegisterHotkeys()
        {
            var hotkeys = settings.Hotkeys;
            for (var i = 0; i < hotkeys.Length; i++)
            {
                Hotkeys.UnregisterHotKey(messages.Handle, i + 1);
                if (hotkeys[i].Length > 0 && !Hotkeys.Register(messages.Handle, i + 1, hotkeys[i])) Log.Write("shortcut " + hotkeys[i] + " is taken by another app");
            }
        }

        IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message != 0x0312) return IntPtr.Zero;
            handled = true;
            RunShortcut(Shortcuts[wParam.ToInt32() - 1]);
            return IntPtr.Zero;
        }

        async void RunShortcut(string name)
        {
            if (switching) return;
            switching = true;
            try
            {
                var switches = CaseSwitches.Load();
                if (name == "lights") await switches.SetLightsOffAsync(!switches.LightsOff, settings.LightsExcluded);
                else if (name == "screens") await switches.SetScreensOffAsync(!switches.ScreensOff, settings.ScreensExcluded);
                else await AllOff(switches);
                pressed?.TrySetResult(null);
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException || error is IOException)
            {
                Log.Write("shortcut: " + error.Message);
                pressed?.TrySetResult(error.Message);
            }
            finally
            {
                switching = dark = false;
                pressed = null;
            }
        }

        async Task<Dictionary<string, object>> PressAsync(string name)
        {
            if (dark)
            {
                MonitorsOff.Wake();
                for (var attempt = 0; attempt < 40 && dark; attempt++) await Task.Delay(250);
                return dark ? Answer("Error", "The PC stayed dark") : Answer("Say", "Everything is back on");
            }
            if (switching) return Answer("Error", "Stagehand is still switching");
            var outcome = pressed = new TaskCompletionSource<string>();
            RunShortcut(name);
            var problem = await outcome.Task;
            if (problem != null) return Answer("Error", problem);
            var switches = CaseSwitches.Load();
            return Answer("Say", name == "lights" ? "The lights are " + (switches.LightsOff ? "off" : "on")
                : name == "screens" ? "The screens are " + (switches.ScreensOff ? "off" : "on")
                : switches.LightsOff && switches.ScreensOff ? "Everything is off until you touch the PC" : "The monitors are off, but the case did not answer");
        }

        static Dictionary<string, object> Answer(string key, string text) => new Dictionary<string, object> { [key] = text };

        public static Task<Dictionary<string, object>> Press(string name)
        {
            if (!Shortcuts.Contains(name)) throw new ArgumentException("Unknown shortcut " + name);
            return running.window.Dispatcher.InvokeAsync(() => running.PressAsync(name)).Task.Unwrap();
        }

        public static Task<Dictionary<string, object>> View(string seconds)
        {
            var time = ViewingTime(seconds);
            return running.window.Dispatcher.InvokeAsync(() =>
            {
                MonitorsOff.View(time);
                return State();
            }).Task;
        }

        public static TimeSpan ViewingTime(string seconds) =>
            int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var time) && time <= 60
                ? TimeSpan.FromSeconds(time) : throw new ArgumentException("Viewing takes 0 to 60 seconds");

        public static Dictionary<string, object> State()
        {
            var switches = CaseSwitches.Load();
            return new Dictionary<string, object> { ["Lights"] = !switches.LightsOff, ["Screens"] = !switches.ScreensOff, ["EverythingOff"] = running?.dark == true };
        }

        async Task AllOff(CaseSwitches before)
        {
            await SwitchForAllOff(switches => switches.SetLightsOffAsync(true, settings.LightsExcluded));
            await SwitchForAllOff(switches => switches.SetScreensOffAsync(true, settings.ScreensExcluded));
            dark = true;
            pressed?.TrySetResult(null);
            await MonitorsOff.UntilWokenAsync();
            if (!before.LightsOff) await SwitchForAllOff(switches => switches.SetLightsOffAsync(false, settings.LightsExcluded));
            if (!before.ScreensOff) await SwitchForAllOff(switches => switches.SetScreensOffAsync(false, settings.ScreensExcluded));
        }

        static async Task SwitchForAllOff(Func<CaseSwitches, Task> change)
        {
            try
            {
                await change(CaseSwitches.Load());
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is InvalidOperationException || error is IOException)
            {
                Log.Write("everything off: " + error.Message);
            }
        }
    }
}
