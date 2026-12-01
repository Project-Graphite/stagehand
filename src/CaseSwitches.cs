using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace Stagehand
{
    sealed class CaseSwitches
    {
        public bool LightsOff;
        public bool ScreensOff;
        public string LightingBefore = "";
        public bool CoolerScreenWasOn;
        public Dictionary<string, int> FanScreenBrightnessBefore = new Dictionary<string, int>();
        public Dictionary<string, int> FanScreenLastLevel = new Dictionary<string, int>();
        public int CaseScreenBrightnessBefore;
        public int CaseScreenBacklightBefore;
        public string ScreensSwitched = "";
        public bool LightsOffByRule;
        public bool ScreensOffByRule;

        public const string FileName = "switches.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static CaseSwitches Load()
        {
            return File.Exists(FilePath)
                ? new JavaScriptSerializer().Deserialize<CaseSwitches>(File.ReadAllText(FilePath, Encoding.UTF8))
                : new CaseSwitches();
        }

        public void Save()
        {
            Directory.CreateDirectory(Log.DataDir);
            File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this), Encoding.UTF8);
        }

        public const string CoolerScreen = "cooler", FanScreens = "fans", CaseScreen = "case";

        public static HashSet<string> Ids(string list) => new HashSet<string>((list ?? "").Split(',').Where(id => id.Length > 0));

        public int FanScreenRestoreLevel(string hubId) => FanScreenLastLevel.TryGetValue(hubId, out var level) && level > 0 ? level : 100;

        public async Task SetLightsOffAsync(bool off, string excluded)
        {
            if (off == LightsOff) return;
            if (off)
            {
                LightsOff = true;
                Save();
                try
                {
                    await Task.Delay(400);
                    LightingBefore = CaseLighting.TakeSnapshot();
                    await LConnect.Post(LConnect.SetLighting, LConnect.Solid(LightingBefore, Colors.Black, Ids(excluded)));
                }
                catch
                {
                    LightsOff = false;
                    Save();
                    throw;
                }
                CaseLighting.ForgetSnapshot();
            }
            else
            {
                await LightingProfiles.RestoreAsync(LightingBefore);
                LightsOff = false;
            }
            Save();
        }

        public async Task SetScreensOffAsync(bool off, string excluded)
        {
            if (off == ScreensOff) return;
            var kinds = off ? new HashSet<string> { CoolerScreen, FanScreens, CaseScreen } : Ids(ScreensSwitched);
            if (off)
            {
                kinds.ExceptWith(Ids(excluded));
                ScreensSwitched = string.Join(",", kinds);
                CoolerScreenWasOn = false;
                if (kinds.Contains(CoolerScreen))
                    foreach (var cooler in await LConnect.Controllers(LConnect.CoolerType))
                        CoolerScreenWasOn |= (bool)await LConnect.Device(cooler, "GetIsScreenOn", "");
                FanScreenBrightnessBefore = new Dictionary<string, int>();
                if (kinds.Contains(FanScreens))
                    foreach (var fans in (await LConnect.Controllers(LConnect.FanScreenType)).Take(1))
                        foreach (var group in await LConnect.FanScreenGroups(fans))
                        {
                            var hubId = (string)group["HubID"];
                            var level = Convert.ToInt32(group["Brightness"]);
                            FanScreenBrightnessBefore[hubId] = FanScreenLastLevel[hubId] = level > 0 ? level : FanScreenRestoreLevel(hubId);
                        }
                if (kinds.Contains(CaseScreen))
                {
                    var screen = await LConnect.CaseScreen(LConnect.CaseScreenStandalone);
                    if (screen != null) CaseScreenBrightnessBefore = Convert.ToInt32(await LConnect.UntilBound(screen, "GetScreenBrightness", ""));
                    else CaseScreenBacklightBefore = DisplayBacklight.Read() ?? DisplayBacklight.Unknown;
                }
                await ApplyScreensOffAsync();
            }
            else
            {
                if (kinds.Contains(CoolerScreen))
                    foreach (var cooler in await LConnect.Controllers(LConnect.CoolerType))
                        await LConnect.Device(cooler, "SetIsScreenOn", CoolerScreenWasOn ? "true" : "false");
                if (kinds.Contains(FanScreens))
                    foreach (var fans in (await LConnect.Controllers(LConnect.FanScreenType)).Take(1))
                        foreach (var group in FanScreenBrightnessBefore)
                            await LConnect.SetFanScreenBrightness(fans, group.Key, group.Value);
                if (kinds.Contains(CaseScreen))
                {
                    var screen = await LConnect.CaseScreen(LConnect.CaseScreenStandalone);
                    if (screen != null) await LConnect.UntilBound(screen, "SetScreenBrightness", CaseScreenBrightnessBefore.ToString());
                    else
                    {
                        var level = CaseScreenBacklightBefore >= 1 && CaseScreenBacklightBefore <= 100 ? CaseScreenBacklightBefore : 100;
                        DisplayBacklight.SetPanel(level);
                        DisplayBacklight.Set(level);
                    }
                }
            }
            ScreensOff = off;
            Save();
        }

        public async Task ApplyScreensOffAsync()
        {
            var kinds = Ids(ScreensSwitched);
            if (kinds.Contains(CoolerScreen))
                foreach (var cooler in await LConnect.Controllers(LConnect.CoolerType))
                    await LConnect.Device(cooler, "SetIsScreenOn", "false");
            if (kinds.Contains(FanScreens))
                foreach (var fans in (await LConnect.Controllers(LConnect.FanScreenType)).Take(1))
                    foreach (var group in await LConnect.FanScreenGroups(fans))
                        await LConnect.SetFanScreenBrightness(fans, (string)group["HubID"], 0);
            if (kinds.Contains(CaseScreen))
            {
                var screen = await LConnect.CaseScreen(LConnect.CaseScreenStandalone);
                if (screen != null) await LConnect.Device(screen, "SetScreenBrightness", "0");
                else if (!DisplayBacklight.SetPanel(0)) DisplayBacklight.Set(0);
            }
        }

        public bool BlacksOutCaseScreen => ScreensOff && Ids(ScreensSwitched).Contains(CaseScreen);
    }

    static class LConnect
    {
        public const int CoolerType = 17104896, FanScreenType = 16998400;
        public const string CaseScreenDisplayMode = "vid_1a86&pid_ad26", CaseScreenStandalone = "vid_1cbe&pid_a092";
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static readonly HttpClient Http = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:11021/"), Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        public static readonly string DataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Lian-Li", "L-Connect 3") + Path.DirectorySeparatorChar;

        public static async Task<string> Post(string query, string body, int seconds = 10)
        {
            using (var timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(seconds)))
            {
                var response = await Http.PostAsync("?" + query, new StringContent(body, Encoding.UTF8, "application/json"), timeout.Token);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
        }

        public static async Task<object> Device(string path, string type, string body, int seconds = 10)
        {
            var reply = Json.Deserialize<Dictionary<string, object>>(await Post("action=Device&devicePath=" + Uri.EscapeDataString(Convert.ToBase64String(Encoding.UTF8.GetBytes(path))) + "&type=" + type, body, seconds));
            if (!(bool)reply["Success"]) throw new InvalidOperationException(type + " failed: " + reply["Message"]);
            return reply["Data"];
        }

        public const string SetLighting = "action=SetOpenRgbLightEffect";
        const int HoldSpeed = 50000000;

        public static string Solid(string lighting, Color colour, HashSet<string> skip) => Effect(lighting, 3, null, null, new[] { colour }, id => !skip.Contains(id));

        public static string Hold(string lighting, HashSet<string> held) => Effect(lighting, 6, HoldSpeed, null, new[] { Colors.Black }, held.Contains);

        public static string Look(string lighting, FanLook look, HashSet<string> shown) =>
            Effect(lighting, look.Effect, look.Speed > 0 ? 8 - look.Speed : (int?)null, look.Brightness > 0 ? Math.Min(255, 64 * (look.Brightness - 1)) : (int?)null, look.Colours, shown.Contains);

        static string Effect(string lighting, int uiEffect, int? speed, int? brightness, Color[] colours, Func<string, bool> selected)
        {
            var body = Json.Deserialize<Dictionary<string, object>>(lighting);
            body["SelectedList"] = ((IEnumerable)body["MacList"]).Cast<object>().Zip(((IEnumerable)body["SelectedList"]).Cast<object>(), (id, was) => (bool)was && selected(Convert.ToString(id))).ToList();
            var effect = (Dictionary<string, object>)body["LightEffectSet"];
            effect["UIEffect"] = uiEffect;
            effect["UserColors"] = colours.Select(LightingPayload.ColourJson).ToArray();
            if (speed != null) effect["SpeedType"] = speed;
            if (brightness != null) effect["BrightnessType"] = brightness;
            return Json.Serialize(body);
        }

        public static int DeviceSetting(string lighting, string list, string id)
        {
            var index = DeviceIds(lighting).ToList().IndexOf(id);
            return index < 0 ? 0 : Convert.ToInt32(((IEnumerable)Json.Deserialize<Dictionary<string, object>>(lighting)[list]).Cast<object>().ElementAt(index));
        }

        public static readonly string SavedLightingPath = Path.Combine(DataFolder, "device", Md5("openrgb"), Md5("openrgblighting") + ".0");

        public static string SavedLighting()
        {
            try
            {
                using (var gzip = new System.IO.Compression.GZipStream(new FileStream(SavedLightingPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete), System.IO.Compression.CompressionMode.Decompress))
                using (var reader = new StreamReader(gzip, Encoding.UTF8))
                    return Json.Serialize(Json.Deserialize<Dictionary<string, object>>(reader.ReadToEnd())["Data"]);
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException || error is ArgumentException || error is KeyNotFoundException)
            {
                return null;
            }
        }

        static string Md5(string text)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
                return string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }

        static async Task<Dictionary<string, object>> ControllerList()
        {
            return Json.Deserialize<Dictionary<string, object>>(await Post("action=SyncControllerList", ""));
        }

        public static async Task<List<string>> Controllers(int type)
        {
            return (await ControllerList()).Where(controller => Convert.ToInt32(controller.Value) == type).Select(controller => controller.Key).ToList();
        }

        public static async Task<string> CaseScreen(string usbId)
        {
            return (await ControllerList()).Keys.FirstOrDefault(path => path.IndexOf(usbId, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public static async Task<string> WaitForCaseScreen(string usbId)
        {
            for (var attempt = 0; attempt < 40; attempt++)
            {
                var path = await CaseScreen(usbId);
                if (path != null) return path;
                await Task.Delay(500);
            }
            throw new InvalidOperationException("the 9.2-inch screen didn't come back after switching modes");
        }

        public static async Task<object> UntilBound(string path, string type, string body)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    return await Device(path, type, body);
                }
                catch (InvalidOperationException) when (attempt < 30)
                {
                    await Task.Delay(500);
                }
            }
        }

        public static async Task<bool> Available()
        {
            try
            {
                return (await Post("action=Ping", "")).Contains("OK");
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException)
            {
                return false;
            }
        }

        public static async Task<List<KeyValuePair<string, string>>> LightingDevices()
        {
            var devices = ((IEnumerable)Json.DeserializeObject(await Post("action=GetOpenRgbDevice", ""))).Cast<Dictionary<string, object>>().ToList();
            var names = new Dictionary<string, string>();
            foreach (var device in devices)
            {
                var type = Convert.ToInt32(device["Type"]);
                var name = (string)device["Name"];
                var sameType = devices.Where(other => Convert.ToInt32(other["Type"]) == type).ToList();
                names[Convert.ToString(device["devIndex"])] =
                    type == 1 ? "RAM stick " + (sameType.IndexOf(device) + 1)
                    : type == 2 && sameType.Count == 1 ? "Graphics card"
                    : name.StartsWith("ARGB_V2_", StringComparison.Ordinal) ? "ARGB header " + name.Substring(8)
                    : name;
            }
            var saved = SavedLighting() is string lighting ? DeviceIds(lighting).ToList() : new List<string>();
            var wireless = 0;
            return saved.Where(id => names.ContainsKey(id) || !id.All(char.IsDigit)).Concat(names.Keys.Except(saved))
                .Select(id => new KeyValuePair<string, string>(id, names.TryGetValue(id, out var name) ? name : id == "HS2" ? "HydroShift II cooler" : "Wireless fans " + ++wireless))
                .ToList();
        }

        public static async Task<HashSet<string>> OpenRgbDeviceIds()
        {
            var devices = Json.DeserializeObject(await Post("action=GetOpenRgbDevice", "")) as object[];
            return new HashSet<string>((devices ?? new object[0]).Cast<Dictionary<string, object>>().Select(device => Convert.ToString(device["devIndex"])));
        }

        public static IEnumerable<string> DeviceIds(string lighting) => ((IEnumerable)Json.Deserialize<Dictionary<string, object>>(lighting)["MacList"]).Cast<object>().Select(Convert.ToString);

        public static HashSet<string> OpenRgbIds(string lighting) => new HashSet<string>(DeviceIds(lighting).Where(id => id.Length > 0 && id.All(char.IsDigit)));

        public static async Task<List<KeyValuePair<string, string>>> ScreenDevices()
        {
            var screens = new List<KeyValuePair<string, string>>();
            if ((await Controllers(CoolerType)).Count > 0) screens.Add(new KeyValuePair<string, string>(CaseSwitches.CoolerScreen, "Cooler screen"));
            if ((await Controllers(FanScreenType)).Count > 0) screens.Add(new KeyValuePair<string, string>(CaseSwitches.FanScreens, "LCD fan screens"));
            if (await CaseScreen(CaseScreenDisplayMode) != null || await CaseScreen(CaseScreenStandalone) != null) screens.Add(new KeyValuePair<string, string>(CaseSwitches.CaseScreen, "9.2-inch case screen"));
            return screens;
        }

        public static async Task<List<Dictionary<string, object>>> FanScreenGroups(string path)
        {
            return ((IEnumerable)await Device(path, "GetLCDScreensInfo", "")).Cast<Dictionary<string, object>>().ToList();
        }

        public static Task SetFanScreenBrightness(string path, string hubId, int brightness)
        {
            return Device(path, "SetBrightness", Json.Serialize(new Dictionary<string, object> { { "HubID", hubId }, { "Brightness", brightness } }));
        }
    }
}
