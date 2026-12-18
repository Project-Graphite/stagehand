using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Stagehand
{
    sealed class SettingsWindow : Window
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr destination, IntPtr source, out IntPtr thumbnail);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, ref ThumbnailProperties properties);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail, out Size size);
        delegate bool WindowVisitor(IntPtr window, IntPtr parameter);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor, IntPtr parameter);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr window, System.Text.StringBuilder text, int length);

        [StructLayout(LayoutKind.Sequential)] struct Bounds { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct Size { public int Width, Height; }
        [StructLayout(LayoutKind.Sequential)] struct ThumbnailProperties { public int Flags; public Bounds Destination, Source; public byte Opacity; public bool Visible, SourceClientAreaOnly; }

        const string AppOrigin = "https://app.stagehand/";
        internal const string MediaOrigin = "https://media.stagehand/";
        static readonly string[] AllowedLinks = { "https://github.com/Project-Graphite/stagehand" };
        static readonly Dictionary<string, string> MediaTypes = new Dictionary<string, string>
        {
            [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".bmp"] = "image/bmp", [".gif"] = "image/gif", [".webp"] = "image/webp",
            [".mp4"] = "video/mp4", [".m4v"] = "video/mp4", [".mov"] = "video/quicktime", [".wmv"] = "video/x-ms-wmv"
        };

        readonly Settings settings;
        readonly WebView2 web = new WebView2();
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly HttpClient agent = new HttpClient { BaseAddress = new Uri("http://localhost:47820"), Timeout = TimeSpan.FromSeconds(1) };
        readonly NowPlayingWatcher nowPlaying = new NowPlayingWatcher();
        readonly HardwareMonitor hardware = new HardwareMonitor();
        readonly DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        readonly DispatcherTimer pressedIdle = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        readonly Dictionary<string, string> sent = new Dictionary<string, string>();
        ViaKeyboard pressedKeyboard;
        bool watchingPc;
        TrackInfo track;
        SpotifyRemote spotifyRemote;
        bool askingSpotify;
        int artworkVersion;
        List<Dictionary<string, string>> lightDevices = new List<Dictionary<string, string>>(), screenDevices = new List<Dictionary<string, string>>();
        bool caseAvailable;
        IntPtr thumbnail, thumbnailSource;
        Dictionary<string, object> previewRect;

        public SettingsWindow(Settings settings)
        {
            this.settings = settings;
            Title = "Stagehand";
            Width = 1100;
            Height = Math.Min(860, SystemParameters.WorkArea.Height - 48);
            MinWidth = 780;
            MinHeight = 560;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Graphite.Brush(Graphite.Paper);
            web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(Graphite.Paper.R, Graphite.Paper.G, Graphite.Paper.B);
            Content = web;

            SourceInitialized += (s, e) =>
            {
                var dark = 1;
                DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, sizeof(int));
            };
            Loaded += async (s, e) => await StartAsync();
            Closed += (s, e) =>
            {
                tick.Stop();
                ClosePressed();
                PreviewAsync("{}").Wait(500);
                if (settings.WhitePreview != "") Apply(new Dictionary<string, object> { ["WhitePreview"] = "" });
                if (thumbnail != IntPtr.Zero) DwmUnregisterThumbnail(thumbnail);
            };
            nowPlaying.TrackChanged += next => { track = next; artworkVersion++; };
            tick.Tick += (s, e) => Push();
            pressedIdle.Tick += (s, e) => ClosePressed();
            Settings.WatchDataFile(CaseSwitches.FileName, Dispatcher, () => Emit("case", CaseState()));
            Settings.WatchDataFile(LightingProfiles.FileName, Dispatcher, () => Emit("lighting", LightingProfiles.Load().Library()));
            Settings.WatchDataFile("settings.json", Dispatcher, () =>
            {
                var loaded = Settings.Load();
                if (json.Serialize(loaded) == json.Serialize(settings)) return;
                settings.CopyFrom(loaded);
                Emit("settings", settings);
            });
        }

        async Task StartAsync()
        {
            var environment = await CoreWebView2Environment.CreateAsync(null, WebRuntime.UserDataFolder);
            await web.EnsureCoreWebView2Async(environment);
            var core = web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.SetVirtualHostNameToFolderMapping("app.stagehand", WebRuntime.UiFolder, CoreWebView2HostResourceAccessKind.Deny);
            core.AddWebResourceRequestedFilter(MediaOrigin + "*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += ServeMedia;
            core.ContentLoading += (s, e) =>
            {
                sent.Clear();
                watchingPc = false;
            };
            core.WebMessageReceived += async (s, e) => await HandleAsync(e.WebMessageAsJson);
            core.NewWindowRequested += (s, e) => e.Handled = true;
            core.NavigationStarting += (s, e) => e.Cancel = !e.Uri.StartsWith(AppOrigin, StringComparison.Ordinal);
            core.Navigate(AppOrigin + "index.html#/home");
            await nowPlaying.StartAsync();
            tick.Start();
        }

        async Task HandleAsync(string message)
        {
            var request = json.Deserialize<Dictionary<string, object>>(message);
            var id = request["id"];
            try
            {
                var result = await InvokeAsync((string)request["method"], request["params"] as Dictionary<string, object>);
                Post(new Dictionary<string, object> { ["id"] = id, ["ok"] = true, ["result"] = result });
            }
            catch (Exception error)
            {
                Log.Write("settings " + request["method"] + ": " + (error is InvalidOperationException || error is HttpRequestException || error is TaskCanceledException || error is IOException ? error.Message : error.ToString()));
                Post(new Dictionary<string, object> { ["id"] = id, ["ok"] = false, ["error"] = error.Message });
            }
        }

        async Task<object> InvokeAsync(string method, Dictionary<string, object> args)
        {
            switch (method)
            {
                case "state.get": return new Dictionary<string, object> { ["settings"] = settings, ["app"] = AppInfo() };
                case "settings.set": return Apply(args);
                case "ambient.preview": return AmbientPreview.Read(settings);
                case "white.calibration": return await LightingProfiles.WhiteCalibrationAsync();
                case "startup.set":
                    if ((bool)args["enabled"]) StartupShortcut.Create(); else StartupShortcut.Remove();
                    return StartupShortcut.Exists;
                case "case.get": return await LoadCaseAsync();
                case "lighting.get": return await LightingStateAsync();
                case "lighting.profile.create": return (await LightingProfiles.CreateProfileAsync((string)args["name"], (string)args["copyFrom"])).Library();
                case "lighting.profile.save": return (await LightingProfiles.SaveProfileAsync(json.ConvertToType<LightingProfile>(args["profile"]))).Library();
                case "lighting.profile.apply": return (await LightingProfiles.ApplyProfileAsync((string)args["id"])).Library();
                case "lighting.profile.delete": return LightingProfiles.DeleteProfile((string)args["id"]).Library();
                case "lighting.theme.save": return LightingProfiles.SaveTheme(json.ConvertToType<LightingTheme>(args["theme"])).Library();
                case "lighting.theme.apply": return (await LightingProfiles.ApplyThemeAsync((string)args["id"], step => Emit("themeStep", step))).Library();
                case "lighting.theme.snapshot":
                    var snapshot = await LightingProfiles.SnapshotAsync();
                    snapshot.Scene = settings.SceneOverride;
                    snapshot.Keyboard = settings.KeyboardLight.Mode == "Off" ? null : ThemeKeyboard.From(settings.KeyboardLight);
                    snapshot.Mic = settings.MicLight.Mode == "Off" ? null : ThemeMic.From(settings.MicLight);
                    return snapshot;
                case "lighting.theme.delete": return LightingProfiles.DeleteTheme((string)args["id"]).Library();
                case "case.setLights":
                    await CaseSwitches.Load().SetLightsOffAsync(!(bool)args["on"], settings.LightsExcluded);
                    return CaseState();
                case "case.setScreens":
                    await CaseSwitches.Load().SetScreensOffAsync(!(bool)args["on"], settings.ScreensExcluded);
                    return CaseState();
                case "screens.get": return await CaseScreens.StateAsync();
                case "screens.templates": return await CaseScreens.TemplatesAsync((string)args["kind"]);
                case "screens.fan.brightness":
                    await CaseScreens.SetFanBrightnessAsync((string)args["hubId"], Convert.ToInt32(args["level"]));
                    return await CaseScreens.StateAsync();
                case "screens.fan.rotation":
                    await CaseScreens.SetFanRotationAsync((string)args["hubId"], Convert.ToInt32(args["rotation"]));
                    return await CaseScreens.StateAsync();
                case "screens.fan.template":
                    await CaseScreens.ApplyFanTemplateAsync((string)args["hubId"], Convert.ToInt32(args["pos"]), (string)args["id"], Convert.ToInt32(args["scope"]), (bool)args["all"]);
                    return await CaseScreens.StateAsync();
                case "screens.fan.startup":
                    await CaseScreens.ApplyFanStartupAsync((string)args["hubId"], Convert.ToInt32(args["pos"]), (string)args["id"], (bool)args["all"]);
                    return await CaseScreens.StateAsync();
                case "screens.cooler.set":
                    await CaseScreens.SetCoolerAsync(args);
                    return await CaseScreens.StateAsync();
                case "screens.cooler.apply":
                    await CaseScreens.ApplyCoolerAsync((string)args["kind"], (string)args["id"]);
                    return await CaseScreens.StateAsync();
                case "screens.background":
                    var background = ChooseBackground();
                    if (background == null) return null;
                    await CaseScreens.SetFanBackgroundAsync((string)args["hubId"], Convert.ToInt32(args["pos"]), background);
                    return await CaseScreens.StateAsync();
                case "screens.cooler.screensaver":
                    await CaseScreens.SetCoolerScreensaverAsync((string)args["mode"], Convert.ToInt32(args["interval"]), Convert.ToInt32(args["seconds"]));
                    return await CaseScreens.StateAsync();
                case "pc.watch":
                    watchingPc = (bool)args["on"];
                    sent.Remove("pc");
                    if (watchingPc) EmitChanged("pc", hardware.Read());
                    return null;
                case "sleep.start":
                    new SleepTimer { Until = DateTime.UtcNow.AddMinutes(Convert.ToDouble(args["minutes"])), Lights = caseAvailable && settings.SleepLights, Screens = caseAvailable && settings.SleepScreens }.Save();
                    return SleepState();
                case "sleep.cancel":
                    SleepTimer.Cancel();
                    return SleepState();
                case "sync.nudge":
                    if (track == null) throw new InvalidOperationException("Nothing is playing.");
                    SyncNudges.Nudge(track.Key, Convert.ToDouble(args["step"]));
                    Push();
                    return Nudge();
                case "media.control":
                    var action = (string)args["action"];
                    if (action == "playPause") nowPlaying.TogglePlayPause(); else if (action == "next") nowPlaying.Next(); else if (action == "previous") nowPlaying.Previous();
                    else if (action == "shuffle") nowPlaying.ToggleShuffle(); else if (action == "repeat") nowPlaying.CycleRepeat();
                    return null;
                case "media.seek":
                    nowPlaying.Seek(Convert.ToDouble(args["seconds"]));
                    return null;
                case "media.volume":
                    AppVolume.Set(nowPlaying.AppId, Convert.ToDouble(args["level"]));
                    return null;
                case "spotify.like":
                    var liked = (bool)args["liked"];
                    (await agent.PostAsync("/spotify-command", new StringContent(liked ? "like" : "unlike"))).EnsureSuccessStatusCode();
                    if (spotifyRemote != null) spotifyRemote.Liked = liked;
                    Push();
                    return null;
                case "background.choose": return ChooseBackground();
                case "scene.apply": return Apply(new Dictionary<string, object> { ["SceneOverride"] = (string)args["id"] });
                case "rules.get": return AutomationRules.Load().Rules;
                case "rules.save": return AutomationRules.SaveRule(json.ConvertToType<AutomationRule>(args["rule"]), settings).Rules;
                case "rules.delete": return AutomationRules.Delete((string)args["id"]).Rules;
                case "rules.reorder": return AutomationRules.Reorder(json.ConvertToType<List<string>>(args["ids"])).Rules;
                case "apps.running": return Automations.RunningApps();
                case "keyboard.get":
                    using (var keyboard = FindKeyboard()) return KeyboardState(keyboard);
                case "keyboard.key.set":
                    using (var keyboard = FindKeyboard())
                        return keyboard.SetKey((byte)Convert.ToInt32(args["layer"]), (byte)Convert.ToInt32(args["row"]), (byte)Convert.ToInt32(args["column"]), Keycode(args["keycode"]));
                case "keyboard.encoder.set":
                    using (var keyboard = FindKeyboard())
                        return keyboard.SetEncoder((byte)Convert.ToInt32(args["layer"]), (byte)Convert.ToInt32(args["encoder"]), (bool)args["clockwise"], Keycode(args["keycode"]));
                case "keyboard.pressed":
                    try
                    {
                        pressedKeyboard = pressedKeyboard ?? FindKeyboard();
                        pressedIdle.Stop();
                        pressedIdle.Start();
                        return pressedKeyboard.PressedKeys();
                    }
                    catch
                    {
                        ClosePressed();
                        throw;
                    }
                case "keyboard.backup.save":
                    using (var keyboard = FindKeyboard())
                    {
                        var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Back up the keyboard", Filter = "Keyboard backup|*.json", FileName = "AL80 backup.json" };
                        if (dialog.ShowDialog(this) != true) return false;
                        var layers = keyboard.LayerCount;
                        File.WriteAllText(dialog.FileName, json.Serialize(new KeyboardBackup { Keymap = keyboard.ReadKeymap(layers), Encoders = keyboard.ReadEncoders(layers), Macros = keyboard.ReadMacros(), Lighting = keyboard.ReadLighting() }), new System.Text.UTF8Encoding(false));
                        return true;
                    }
                case "keyboard.backup.load":
                    using (var keyboard = FindKeyboard())
                    {
                        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Restore a keyboard backup", Filter = "Keyboard backup|*.json" };
                        if (dialog.ShowDialog(this) != true) return null;
                        var backup = json.Deserialize<KeyboardBackup>(File.ReadAllText(dialog.FileName));
                        if (backup.Keyboard != "AL80" || backup.Keymap == null || backup.Macros == null) throw new InvalidOperationException("That file isn't an AL80 backup from Stagehand.");
                        foreach (var keycode in backup.Keymap.Concat(backup.Encoders ?? new ushort[0])) Keycode(keycode);
                        keyboard.WriteKeymap(backup.Keymap);
                        if (backup.Encoders != null) keyboard.WriteEncoders(backup.Encoders);
                        keyboard.WriteMacros(backup.Macros);
                        keyboard.SetLighting(backup.Lighting, null);
                        keyboard.SaveLighting();
                        return KeyboardState(keyboard);
                    }
                case "keyboard.macros.save":
                    using (var keyboard = FindKeyboard())
                    {
                        keyboard.WriteMacros(json.ConvertToType<byte[]>(args["macros"]));
                        return keyboard.ReadMacros();
                    }
                case "keymaps.get": return KeymapLibrary.Load().Keymaps;
                case "keymaps.save":
                    using (var keyboard = FindKeyboard())
                    {
                        var layers = keyboard.LayerCount;
                        return KeymapLibrary.Add((string)args["name"], keyboard.ReadKeymap(layers), keyboard.ReadEncoders(layers)).Keymaps;
                    }
                case "keymaps.add": return KeymapLibrary.Add((string)args["name"], json.ConvertToType<ushort[]>(args["keymap"]), args["encoders"] == null ? null : json.ConvertToType<ushort[]>(args["encoders"])).Keymaps;
                case "keymaps.rename": return KeymapLibrary.Rename((string)args["id"], (string)args["name"]).Keymaps;
                case "keymaps.delete": return KeymapLibrary.Delete((string)args["id"]).Keymaps;
                case "keymaps.apply": return await ApplyKeymapAsync(KeymapLibrary.Load().Find((string)args["id"]));
                case "dialog.openText": return OpenText((string)args["title"], (string)args["filter"]);
                case "dialog.saveText": return SaveText((string)args["title"], (string)args["filter"], (string)args["fileName"], (string)args["text"]);
                case "backup.export": return Backup.Export(this, settings);
                case "backup.open": return Backup.Open(this, settings);
                case "backup.restore":
                    Backup.Restore(settings, json.ConvertToType<List<string>>(args["parts"]));
                    return null;
                case "lighting.preview": return await PreviewAsync(json.Serialize(args));
                case "keyboard.preview":
                    using (var keyboard = FindKeyboard()) keyboard.ShowEffect((byte)Convert.ToInt32(args["effect"]));
                    return null;
                case "mic.lightMode.get":
                    using (var mic = FindMic()) return mic.LightMode;
                case "mic.lightMode.set":
                    using (var mic = FindMic())
                    {
                        mic.SetLightMode((byte)Convert.ToInt32(args["mode"]));
                        return mic.LightMode;
                    }
                case "audio.get": return new Dictionary<string, object> { ["microphones"] = CoreAudio.Names(CoreAudio.Microphones), ["outputs"] = CoreAudio.Names(CoreAudio.Outputs), ["apps"] = AppVolume.SessionApps() };
                case "wallpaper.list": return WallpaperList();
                case "weather.search": return await OpenMeteo.SearchCitiesAsync((string)args["query"]);
                case "hotkey.set": return SetHotkey(args);
                case "hotkey.clear":
                    SetHotkeyField((string)args["name"], "");
                    return settings;
                case "preview.place":
                    previewRect = args;
                    ShowThumbnail();
                    return null;
                case "diagnostics.get": return await Diagnostics.GetAsync();
                case "diagnostics.openLogFolder":
                    Diagnostics.OpenLogFolder();
                    return null;
                case "update.check": return await UpdateCheck.CheckAsync((bool)args["force"]);
                case "spicetify.repair":
                    var repaired = await Spicetify.RepairAsync();
                    return new Dictionary<string, object> { ["ok"] = repaired.Key, ["detail"] = repaired.Value };
                case "fps.allow": return await Task.Run(() => FrameMonitor.Allow());
                case "app.stop":
                    Program.StopAgent();
                    Close();
                    return null;
                case "app.open":
                    var url = (string)args["url"];
                    if (AllowedLinks.Any(link => url.StartsWith(link, StringComparison.Ordinal))) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                    return null;
                default: throw new InvalidOperationException("Unknown request " + method);
            }
        }

        Dictionary<string, object> AppInfo()
        {
            var screen = ScreenPlacement.FindLyricsScreen(settings.Display);
            double? micGain = null;
            var hasMic = false;
            var micLights = false;
            using (var mic = FifineMic.Find())
                if (mic != null)
                {
                    hasMic = true;
                    micLights = mic.HasLights;
                    micGain = mic.GainDb;
                }
            return new Dictionary<string, object>
            {
                ["version"] = Installer.Version,
                ["startWithWindows"] = StartupShortcut.Exists,
                ["displays"] = System.Windows.Forms.Screen.AllScreens.Where(s => !s.Primary)
                    .Select(s => new Dictionary<string, string> { ["id"] = s.DeviceName, ["label"] = s.DeviceName.Replace(@"\\.\", "") + " · " + s.Bounds.Width + " × " + s.Bounds.Height }).ToList(),
                ["fonts"] = Fonts.SystemFontFamilies.Select(f => f.Source).Distinct().OrderBy(f => f).ToList(),
                ["layouts"] = SceneLayouts.All.Select(layout => new Dictionary<string, object>
                {
                    ["id"] = layout.Id,
                    ["name"] = layout.Name,
                    ["scrim"] = layout.Scrim,
                    ["slots"] = layout.Slots.Select(slot => new Dictionary<string, object>
                    {
                        ["label"] = slot.Label, ["default"] = slot.Default, ["weight"] = slot.Fixed == 0 ? slot.Weight : 0, ["fixed"] = slot.Fixed, ["gap"] = slot.Gap, ["edge"] = slot.Edge, ["minWidth"] = slot.MinWidth, ["line"] = slot.Line, ["tile"] = slot.Tile
                    }).ToList()
                }).ToList(),
                ["widgets"] = SceneWidgets.All.Select(widget => new Dictionary<string, string> { ["id"] = widget.Key, ["label"] = widget.Value }).ToList(),
                ["lyricsScreen"] = screen == null ? null : new Dictionary<string, object> { ["name"] = screen.DeviceName.Replace(@"\\.\", ""), ["width"] = screen.Bounds.Width, ["height"] = screen.Bounds.Height },
                ["gpuName"] = hardware.HasGpu ? hardware.GpuName : null,
                ["hotGpuTemperature"] = Meters.HotGpuTemperature,
                ["hasMic"] = hasMic,
                ["micLights"] = micLights,
                ["micGainDb"] = micGain,
                ["keyboard"] = Hid.Paths().Any(ViaKeyboard.Matches),
                ["fpsAllowed"] = FrameMonitor.Allowed
            };
        }

        static async Task<bool> PreviewAsync(string body)
        {
            try
            {
                (await agent.PostAsync("/preview", new StringContent(body)).ConfigureAwait(false)).EnsureSuccessStatusCode();
                return true;
            }
            catch (Exception failure) when (failure is HttpRequestException || failure is TaskCanceledException)
            {
                return false;
            }
        }

        static FifineMic FindMic() => FifineMic.Find() ?? throw new InvalidOperationException("The mic isn't connected.");

        static ViaKeyboard FindKeyboard() => ViaKeyboard.Find() ?? throw new InvalidOperationException("The keyboard isn't connected by cable.");

        static Dictionary<string, object> KeyboardState(ViaKeyboard keyboard)
        {
            var layers = keyboard.LayerCount;
            return new Dictionary<string, object>
            {
                ["highestEffect"] = keyboard.HighestEffect(),
                ["macroCount"] = keyboard.MacroCount,
                ["macros"] = keyboard.ReadMacros(),
                ["layers"] = layers,
                ["keymap"] = keyboard.ReadKeymap(layers),
                ["encoders"] = keyboard.ReadEncoders(layers)
            };
        }

        internal static ushort Keycode(object value)
        {
            var keycode = Convert.ToUInt16(value);
            if (keycode == 0x7C00 || keycode == 0x7C03) throw new InvalidOperationException("Stagehand doesn't put the bootloader or EEPROM reset on a key.");
            return keycode;
        }

        Settings Apply(Dictionary<string, object> patch)
        {
            var current = json.Serialize(settings);
            var merged = json.Deserialize<Dictionary<string, object>>(current);
            foreach (var change in patch) merged[change.Key] = change.Value;
            var next = json.ConvertToType<Settings>(merged);
            if (json.Serialize(next) == current) return settings;
            settings.CopyFrom(next);
            settings.Save();
            return settings;
        }

        void ClosePressed()
        {
            pressedIdle.Stop();
            pressedKeyboard?.Dispose();
            pressedKeyboard = null;
        }

        async Task<Dictionary<string, object>> LoadCaseAsync()
        {
            caseAvailable = await LConnect.Available();
            if (caseAvailable)
            {
                try
                {
                    lightDevices = Devices(await LConnect.LightingDevices());
                    screenDevices = Devices(await LConnect.ScreenDevices());
                }
                catch (Exception failure) when (failure is HttpRequestException || failure is TaskCanceledException || failure is InvalidOperationException || failure is IOException)
                {
                    Log.Write("case devices: " + failure.Message);
                }
            }
            return CaseState();
        }

        async Task<Dictionary<string, object>> LightingStateAsync()
        {
            await LoadCaseAsync();
            var state = LightingProfiles.Load().Library();
            state["available"] = caseAvailable;
            state["effects"] = LightingEffects.All;
            state["devices"] = lightDevices;
            state["screen"] = caseAvailable ? await LightingProfiles.ScreenInfoAsync() : null;
            return state;
        }

        static List<Dictionary<string, string>> Devices(List<KeyValuePair<string, string>> devices) =>
            devices.Select(device => new Dictionary<string, string> { ["id"] = device.Key, ["name"] = device.Value }).ToList();

        Dictionary<string, object> CaseState()
        {
            var switches = CaseSwitches.Load();
            return new Dictionary<string, object>
            {
                ["available"] = caseAvailable,
                ["lightsOff"] = switches.LightsOff,
                ["screensOff"] = switches.ScreensOff,
                ["lightDevices"] = lightDevices,
                ["screenDevices"] = screenDevices
            };
        }

        static Dictionary<string, object> SleepState()
        {
            var timer = SleepTimer.Load();
            return new Dictionary<string, object> { ["until"] = timer?.Until.ToUniversalTime().ToString("o") };
        }

        double Nudge() => track != null && SyncNudges.Load().TryGetValue(track.Key, out var value) ? value : 0;

        Task<Dictionary<string, object>> ApplyKeymapAsync(SavedKeymap saved)
        {
            Action<double> report = fraction => Dispatcher.BeginInvoke(new Action(() => Emit("keymapProgress", fraction)));
            return Task.Run(() =>
            {
                using (var keyboard = FindKeyboard())
                {
                    keyboard.WriteKeymap(saved.Keymap, fraction => report(fraction * 0.9));
                    if (saved.Encoders != null) keyboard.WriteEncoders(saved.Encoders, fraction => report(0.9 + fraction * 0.1));
                    return KeyboardState(keyboard);
                }
            });
        }

        Dictionary<string, string> OpenText(string title, string filter)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = title, Filter = filter };
            if (dialog.ShowDialog(this) != true) return null;
            if (new FileInfo(dialog.FileName).Length > 8 * 1024 * 1024) throw new InvalidOperationException("That file is too large.");
            return new Dictionary<string, string> { ["name"] = Path.GetFileNameWithoutExtension(dialog.FileName), ["text"] = File.ReadAllText(dialog.FileName) };
        }

        bool SaveText(string title, string filter, string fileName, string text)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog { Title = title, Filter = filter, FileName = fileName };
            if (dialog.ShowDialog(this) != true) return false;
            File.WriteAllText(dialog.FileName, text, new System.Text.UTF8Encoding(false));
            return true;
        }

        string ChooseBackground()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose a background",
                Filter = "Video or image|*.mp4;*.m4v;*.mov;*.wmv;*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.webp|All files|*.*"
            };
            return dialog.ShowDialog(this) == true ? dialog.FileName : null;
        }

        static Dictionary<string, object> WallpaperList() => new Dictionary<string, object>
        {
            ["available"] = WallpaperEngine.Executable() != null,
            ["items"] = WallpaperEngine.List().Select(wallpaper => new Dictionary<string, object>
            {
                ["file"] = wallpaper.File,
                ["title"] = wallpaper.Title,
                ["type"] = wallpaper.Type,
                ["preview"] = wallpaper.PreviewPath == null ? null : MediaOrigin + "wallpaper?file=" + Uri.EscapeDataString(wallpaper.File)
            }).ToList()
        };

        Settings SetHotkey(Dictionary<string, object> args)
        {
            var modifiers = ModifierKeys.None;
            if ((bool)args["ctrl"]) modifiers |= ModifierKeys.Control;
            if ((bool)args["alt"]) modifiers |= ModifierKeys.Alt;
            if ((bool)args["shift"]) modifiers |= ModifierKeys.Shift;
            if ((bool)args["win"]) modifiers |= ModifierKeys.Windows;
            var hotkey = Hotkeys.Format(modifiers, KeyInterop.KeyFromVirtualKey(Convert.ToInt32(args["keyCode"])));
            if (!settings.Hotkeys.Contains(hotkey))
            {
                var handle = new WindowInteropHelper(this).Handle;
                if (!Hotkeys.Register(handle, 99, hotkey)) throw new InvalidOperationException(Hotkeys.Display(hotkey) + " is already used by another app.");
                Hotkeys.UnregisterHotKey(handle, 99);
            }
            SetHotkeyField((string)args["name"], hotkey);
            return settings;
        }

        void SetHotkeyField(string name, string hotkey) => Apply(new Dictionary<string, object> { ["Hotkey" + name] = hotkey });

        void Push()
        {
            var snapshot = nowPlaying.Poll();
            if (snapshot.Track == null) track = null;
            if (track?.Source == "Spotify") _ = RefreshSpotifyAsync();
            var spotify = track != null && spotifyRemote != null && SpotifyLyrics.SameTrack(spotifyRemote.Title, spotifyRemote.Artist, track) ? spotifyRemote : null;
            EmitChanged("nowPlaying", track == null ? null : new Dictionary<string, object>
            {
                ["title"] = track.Title,
                ["artist"] = track.Artist,
                ["album"] = track.Album,
                ["durationSeconds"] = track.DurationSeconds,
                ["positionSeconds"] = Math.Min(track.DurationSeconds > 0 ? track.DurationSeconds : double.MaxValue, nowPlaying.Predict()),
                ["playing"] = snapshot.IsPlaying,
                ["shuffle"] = snapshot.Shuffle,
                ["repeat"] = snapshot.Repeat?.ToString(),
                ["volume"] = AppVolume.Get(nowPlaying.AppId),
                ["spotify"] = spotify == null ? null : new Dictionary<string, object>
                {
                    ["liked"] = spotify.Liked,
                    ["queue"] = spotify.Queue.Select(queued => new Dictionary<string, string> { ["title"] = queued.Title, ["artist"] = queued.Artist, ["cover"] = queued.Cover }).ToList()
                },
                ["artwork"] = track.Artwork == null ? null : MediaOrigin + "artwork?v=" + artworkVersion,
                ["lyrics"] = LyricsStatus.Load() is var status && status["Key"] == track.Key ? status["Status"] : "",
                ["lyricsSource"] = status["Key"] == track.Key && status.TryGetValue("Source", out var lyricsSource) ? lyricsSource : "",
                ["nudgeSeconds"] = Nudge()
            });
            if (watchingPc) EmitChanged("pc", hardware.Read());
            EmitChanged("sleep", SleepState());
            EmitChanged("automations", Program.AgentRunning ? AutomationState.Load() : new AutomationState());
            ShowThumbnail();
        }

        void EmitChanged(string name, object data)
        {
            var payload = json.Serialize(data);
            if (sent.TryGetValue(name, out var last) && last == payload) return;
            sent[name] = payload;
            Emit(name, data);
        }

        async Task RefreshSpotifyAsync()
        {
            if (askingSpotify) return;
            askingSpotify = true;
            try
            {
                spotifyRemote = json.Deserialize<SpotifyRemote>(await agent.GetStringAsync("/spotify-remote"));
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException)
            {
                spotifyRemote = null;
            }
            finally
            {
                askingSpotify = false;
            }
        }

        void Emit(string name, object data) => Post(new Dictionary<string, object> { ["event"] = name, ["data"] = data });

        void Post(object message) => web.CoreWebView2?.PostWebMessageAsJson(json.Serialize(message));

        static string QueryValue(string uri, string name) =>
            new Uri(uri).Query.TrimStart('?').Split('&').Select(pair => pair.Split(new[] { '=' }, 2)).Where(pair => pair.Length == 2 && pair[0] == name).Select(pair => Uri.UnescapeDataString(pair[1])).FirstOrDefault();

        void Respond(CoreWebView2WebResourceRequestedEventArgs e, Stream body, string type) =>
            e.Response = body == null
                ? web.CoreWebView2.Environment.CreateWebResourceResponse(null, 404, "Not Found", "")
                : web.CoreWebView2.Environment.CreateWebResourceResponse(body, 200, "OK", "Content-Type: " + type);

        void ServeMedia(object sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            var path = new Uri(e.Request.Uri).AbsolutePath;
            string file = null;
            if (path == "/artwork" && track?.Artwork != null)
            {
                Respond(e, new MemoryStream(track.Artwork), "image/jpeg");
                return;
            }
            if (path == "/media" && QueryValue(e.Request.Uri, "path") is string mediaPath && (string.Equals(settings.Backdrop.MediaPath, mediaPath, StringComparison.OrdinalIgnoreCase) || settings.Scenes.Any(scene => string.Equals(scene.MediaPath, mediaPath, StringComparison.OrdinalIgnoreCase)))) file = mediaPath;
            else if (path == "/wallpaper" && QueryValue(e.Request.Uri, "file") is string project) file = WallpaperEngine.Find(project)?.PreviewPath;
            else if (path == "/lconnect") file = CaseScreens.Resolve(QueryValue(e.Request.Uri, "path"));
            else if (path == "/screen-still" && CaseScreens.Still(QueryValue(e.Request.Uri, "key")) is byte[] still)
            {
                Respond(e, new MemoryStream(still), "image/jpeg");
                return;
            }
            if (file != null && File.Exists(file) && MediaTypes.TryGetValue(Path.GetExtension(file).ToLowerInvariant(), out var type)) Respond(e, new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), type);
            else Respond(e, null, null);
        }

        static IntPtr FindLyricsWindow()
        {
            var self = (uint)Process.GetCurrentProcess().Id;
            var title = new System.Text.StringBuilder(16);
            var found = IntPtr.Zero;
            EnumWindows((window, parameter) =>
            {
                if (!IsWindowVisible(window) || GetWindowThreadProcessId(window, out var owner) == 0 || owner == self) return true;
                title.Clear();
                GetWindowText(window, title, title.Capacity);
                if (title.ToString() != "Stagehand") return true;
                try
                {
                    if (Process.GetProcessById((int)owner).ProcessName != "Stagehand") return true;
                }
                catch (ArgumentException)
                {
                    return true;
                }
                found = window;
                return false;
            }, IntPtr.Zero);
            return found;
        }

        void ShowThumbnail()
        {
            var source = FindLyricsWindow();
            if (source != thumbnailSource)
            {
                if (thumbnail != IntPtr.Zero) DwmUnregisterThumbnail(thumbnail);
                thumbnail = IntPtr.Zero;
                thumbnailSource = source;
                if (source != IntPtr.Zero && DwmRegisterThumbnail(new WindowInteropHelper(this).Handle, source, out var registered) == 0) thumbnail = registered;
            }
            if (thumbnail == IntPtr.Zero) return;
            var properties = new ThumbnailProperties { Flags = 0x8, Visible = false };
            if (previewRect != null && DwmQueryThumbnailSourceSize(thumbnail, out var size) == 0)
            {
                int Number(string key) => (int)Math.Round(Convert.ToDouble(previewRect[key]));
                var x = Number("x");
                var y = Number("y");
                properties = new ThumbnailProperties
                {
                    Flags = 0x1 | 0x2 | 0x4 | 0x8 | 0x10,
                    Destination = new Bounds { Left = x, Top = y, Right = x + Number("width"), Bottom = y + Number("height") },
                    Source = new Bounds { Left = 0, Top = (int)Math.Round(size.Height * Convert.ToDouble(previewRect["clipTop"])), Right = size.Width, Bottom = (int)Math.Round(size.Height * Convert.ToDouble(previewRect["clipBottom"])) },
                    Opacity = 255,
                    Visible = true,
                    SourceClientAreaOnly = true
                };
            }
            DwmUpdateThumbnailProperties(thumbnail, ref properties);
        }
    }
}
