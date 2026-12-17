using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Windows.Media.Control;

namespace Stagehand
{
    static class Spicetify
    {
        const string Extension = "stagehand.js";
        static readonly string CliDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "spicetify");
        static readonly string Cli = Path.Combine(CliDir, "spicetify.exe");
        static readonly string UserDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "spicetify");
        static readonly string ExtensionPath = Path.Combine(UserDir, "Extensions", Extension);
        static readonly string MarketplaceDir = Path.Combine(UserDir, "CustomApps", "marketplace");
        static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        static readonly Regex Ansi = new Regex(@"\x1B\[[0-9;]*m");

        public static async Task KeepPatchedAsync(Settings settings)
        {
            var retryAt = DateTime.MinValue;
            while (true)
            {
                if (settings.KeepSpotifyPatched && DateTime.UtcNow >= retryAt)
                {
                    try
                    {
                        await PatchAsync(false);
                    }
                    catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is IOException || error is UnauthorizedAccessException || error is InvalidDataException || error is InvalidOperationException || error is ArgumentException || error is System.ComponentModel.Win32Exception)
                    {
                        Log.Write("spicetify: " + error.Message + ", trying again in 30 minutes");
                        retryAt = DateTime.UtcNow.AddMinutes(30);
                    }
                }
                await Task.Delay(TimeSpan.FromMinutes(1));
            }
        }

        public static KeyValuePair<bool, string> State()
        {
            var spotify = Path.Combine(SpotifyDir(), "Spotify.exe");
            if (!File.Exists(spotify)) return new KeyValuePair<bool, string>(false, "Spotify not installed");
            if (!File.Exists(Cli)) return new KeyValuePair<bool, string>(false, "Not installed");
            var version = FileVersionInfo.GetVersionInfo(spotify).ProductVersion;
            if (File.Exists(Path.Combine(SpotifyDir(), "Apps", "xpui.spa"))) return new KeyValuePair<bool, string>(false, "Spotify " + version + " not patched yet");
            if (!ExtensionCurrent() || !Listed("extensions", Extension)) return new KeyValuePair<bool, string>(false, "Stagehand extension missing");
            return new KeyValuePair<bool, string>(true, "Spotify " + version + " patched");
        }

        public static Task<KeyValuePair<bool, string>> RepairAsync() => Task.Run(async () =>
        {
            Log.Write("spicetify: repair asked for");
            await PatchAsync(true);
            return State();
        });

        static async Task PatchAsync(bool repair)
        {
            using (var gate = new Semaphore(1, 1, "Stagehand.Spicetify"))
            {
                if (!gate.WaitOne(repair ? TimeSpan.FromMinutes(5) : TimeSpan.Zero))
                {
                    if (repair) throw new InvalidOperationException("Spicetify is still busy with another run");
                    return;
                }
                try
                {
                    await PatchHeldAsync(repair);
                }
                finally
                {
                    gate.Release();
                }
            }
        }

        static async Task PatchHeldAsync(bool repair)
        {
            var spotifyDir = SpotifyDir();
            if (!File.Exists(Path.Combine(spotifyDir, "Spotify.exe")))
            {
                if (repair) throw new InvalidOperationException("Spotify isn't installed");
                return;
            }
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            if (!File.Exists(Cli)) await InstallCliAsync();
            var changed = false;
            if (!File.Exists(Path.Combine(MarketplaceDir, "manifest.json")))
            {
                await InstallMarketplaceAsync();
                changed = true;
            }
            if (!ExtensionCurrent())
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ExtensionPath));
                File.WriteAllBytes(ExtensionPath, EmbeddedExtension());
                changed = true;
            }
            if (!Listed("extensions", Extension))
            {
                Run("config", "extensions", Extension);
                changed = true;
            }
            var updated = File.Exists(Path.Combine(spotifyDir, "Apps", "xpui.spa"));
            if (!repair && !updated && !changed) return;
            var running = Process.GetProcessesByName("Spotify").Length > 0;
            if (!repair && running && await SpotifyPlayingAsync()) return;
            var restart = running ? new string[0] : new[] { "-n" };
            Log.Write("spicetify: " + (updated ? "Spotify " + FileVersionInfo.GetVersionInfo(Path.Combine(spotifyDir, "Spotify.exe")).ProductVersion + " is unpatched" : repair ? "patching Spotify again from a fresh backup" : "the Stagehand extension changed") + ", applying");
            try
            {
                Run(restart.Concat(updated ? new[] { "backup", "apply" } : repair ? new[] { "restore", "backup", "apply" } : new[] { "apply" }).ToArray());
            }
            catch (InvalidOperationException error) when (updated || repair)
            {
                Log.Write("spicetify: " + error.Message + ", upgrading Spicetify");
                Run(restart.Concat(new[] { "upgrade" }).ToArray());
            }
            if (File.Exists(Path.Combine(spotifyDir, "Apps", "xpui.spa"))) throw new InvalidOperationException("Spotify is still unpatched after applying");
            Log.Write("spicetify: patched");
        }

        static async Task<bool> SpotifyPlayingAsync()
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            return manager.GetSessions().Any(session =>
                session.SourceAppUserModelId.StartsWith("Spotify", StringComparison.OrdinalIgnoreCase)
                && session.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing);
        }

        static async Task InstallCliAsync()
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/spicetify/cli/releases/latest");
            request.Headers.UserAgent.ParseAdd("Stagehand/" + UpdateCheck.Current);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            string download;
            using (var response = await Http.SendAsync(request))
            {
                response.EnsureSuccessStatusCode();
                var release = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(await response.Content.ReadAsStringAsync());
                download = ((System.Collections.IEnumerable)release["assets"]).Cast<Dictionary<string, object>>()
                    .Select(asset => (string)asset["browser_download_url"])
                    .FirstOrDefault(url => url.StartsWith("https://github.com/spicetify/cli/releases/download/", StringComparison.Ordinal) && url.EndsWith("-windows-x64.zip", StringComparison.Ordinal))
                    ?? throw new InvalidOperationException("the latest Spicetify release has no Windows x64 download");
            }
            Log.Write("spicetify: installing " + download);
            await ExtractAsync(download, CliDir, "");
        }

        static async Task InstallMarketplaceAsync()
        {
            Log.Write("spicetify: installing Marketplace");
            await ExtractAsync("https://github.com/spicetify/marketplace/releases/latest/download/marketplace.zip", MarketplaceDir, "marketplace-dist/");
            var theme = Path.Combine(UserDir, "Themes", "marketplace");
            Directory.CreateDirectory(theme);
            File.WriteAllBytes(Path.Combine(theme, "color.ini"), await Http.GetByteArrayAsync("https://raw.githubusercontent.com/spicetify/marketplace/main/resources/color.ini"));
            if (!Listed("custom_apps", "marketplace")) Run("config", "custom_apps", "marketplace");
            if (Setting("current_theme") == "") Run("config", "current_theme", "marketplace", "inject_css", "1", "replace_colors", "1");
        }

        static async Task ExtractAsync(string url, string folder, string prefix)
        {
            var root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
            using (var archive = new ZipArchive(new MemoryStream(await Http.GetByteArrayAsync(url))))
            {
                foreach (var entry in archive.Entries.Where(entry => entry.Name.Length > 0 && entry.FullName.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    var target = Path.GetFullPath(Path.Combine(root, entry.FullName.Substring(prefix.Length)));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(entry.FullName + " leaves the folder it is extracted to");
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target, true);
                }
            }
        }

        static void Run(params string[] args)
        {
            var output = new List<string>();
            var start = new ProcessStartInfo(Cli, string.Join(" ", new[] { "-q" }.Concat(args)))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var process = new Process { StartInfo = start })
            {
                DataReceivedEventHandler collect = (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(e.Data)) return;
                    lock (output) output.Add(Ansi.Replace(e.Data, "").Trim());
                };
                process.OutputDataReceived += collect;
                process.ErrorDataReceived += collect;
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(180000))
                {
                    process.Kill();
                    throw new InvalidOperationException("spicetify " + string.Join(" ", args) + " timed out");
                }
                if (process.ExitCode == 0) return;
                lock (output) throw new InvalidOperationException("spicetify " + string.Join(" ", args) + " exited with code " + process.ExitCode + ": " + string.Join(" / ", output.Skip(Math.Max(0, output.Count - 3))));
            }
        }

        static string SpotifyDir()
        {
            var configured = Setting("spotify_path");
            return configured.Length > 0 ? configured : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spotify");
        }

        static string Setting(string key)
        {
            var config = Path.Combine(UserDir, "config-xpui.ini");
            if (!File.Exists(config)) return "";
            var pattern = new Regex(@"^\s*" + Regex.Escape(key) + @"\s*=(.*)$");
            return File.ReadLines(config).Select(line => pattern.Match(line)).Where(match => match.Success).Select(match => match.Groups[1].Value.Trim()).FirstOrDefault() ?? "";
        }

        static bool Listed(string key, string item) => Setting(key).Split('|').Any(entry => entry.Trim() == item);

        static bool ExtensionCurrent() => File.Exists(ExtensionPath) && File.ReadAllBytes(ExtensionPath).SequenceEqual(EmbeddedExtension());

        static byte[] EmbeddedExtension()
        {
            using (var source = typeof(Spicetify).Assembly.GetManifestResourceStream(Extension))
            using (var copy = new MemoryStream())
            {
                source.CopyTo(copy);
                return copy.ToArray();
            }
        }
    }
}
