using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Stagehand
{
    static class Diagnostics
    {
        static readonly Regex ErrorLine = new Regex(@"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d .*(error|exception|fail|unhandled|unobserved|exited with code|timed out|refused|denied|status code)", RegexOptions.IgnoreCase);

        public static async Task<Dictionary<string, object>> GetAsync()
        {
            var lConnect = await LConnect.Available();
            var openRgb = await OpenRgbCheckAsync(lConnect);
            var devices = await Task.Run(() =>
            {
                using (var mic = FifineMic.Find()) return new[] { Hid.Paths().Any(ViaKeyboard.Matches), mic != null };
            });
            var lines = Log.Tail(256 * 1024);
            var agent = Program.AgentProcess();
            var spicetify = Spicetify.State();
            return new Dictionary<string, object>
            {
                ["version"] = UpdateCheck.Current,
                ["checks"] = new[]
                {
                    Check("openrgb", "OpenRGB", openRgb.Key, openRgb.Value),
                    Check("lconnect", "L-Connect 3", lConnect, lConnect ? "Running" : "Not running"),
                    Check("keyboard", "Keyboard", devices[0], devices[0] ? "Connected by cable" : "Not found"),
                    Check("mic", "Microphone", devices[1], devices[1] ? "Connected" : "Not found"),
                    Check("spicetify", "Spicetify", spicetify.Key, spicetify.Value)
                },
                ["agent"] = new Dictionary<string, object>
                {
                    ["running"] = agent != null,
                    ["uptimeSeconds"] = agent == null ? (double?)null : Math.Round((DateTime.Now - agent.StartTime).TotalSeconds),
                    ["version"] = agent == null ? null : AgentVersion(agent)
                },
                ["errors"] = lines.Where(line => ErrorLine.IsMatch(line)).Reverse().Take(20).Reverse().ToList(),
                ["log"] = lines.Reverse().Take(200).Reverse().ToList()
            };
        }

        public static void OpenLogFolder()
        {
            Directory.CreateDirectory(Log.DataDir);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + Log.DataDir + "\"") { UseShellExecute = false });
        }

        static Dictionary<string, object> Check(string id, string label, bool ok, string detail) =>
            new Dictionary<string, object> { ["id"] = id, ["label"] = label, ["ok"] = ok, ["detail"] = detail };

        static async Task<KeyValuePair<bool, string>> OpenRgbCheckAsync(bool lConnect)
        {
            if (!lConnect) return new KeyValuePair<bool, string>(false, "Needs L-Connect 3");
            try
            {
                var count = (await LConnect.OpenRgbDevices()).Count;
                return new KeyValuePair<bool, string>(count > 0, count == 0 ? "No devices listed" : count + (count == 1 ? " device" : " devices"));
            }
            catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is ArgumentException || error is InvalidOperationException)
            {
                return new KeyValuePair<bool, string>(false, error.Message);
            }
        }

        static string AgentVersion(Process agent)
        {
            try
            {
                return agent.MainModule.FileVersionInfo.ProductVersion;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return null;
            }
        }
    }
}
