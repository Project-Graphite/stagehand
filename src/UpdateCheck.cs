using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Stagehand
{
    sealed class ReleaseInfo
    {
        public DateTime CheckedAt;
        public string Tag = "";
        public string ReleaseUrl = "";
        public string DownloadUrl = "";
    }

    static class UpdateCheck
    {
        const string Repository = "https://github.com/Project-Graphite/stagehand/";
        static readonly string CachePath = Path.Combine(Log.DataDir, "update.json");
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        public static string Current => Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;

        public static async Task<Dictionary<string, object>> CheckAsync(bool force)
        {
            var release = Cached();
            var offline = false;
            if (force || release == null || DateTime.UtcNow - release.CheckedAt >= TimeSpan.FromDays(1))
            {
                try
                {
                    release = await FetchAsync();
                    DataFile.Write(CachePath, Json.Serialize(release));
                }
                catch (Exception error) when (error is HttpRequestException || error is TaskCanceledException || error is ArgumentException || error is InvalidOperationException)
                {
                    Log.Write("update check: " + error.Message);
                    offline = true;
                }
            }
            var latest = release == null ? null : Parse(release.Tag);
            var current = Parse(Current);
            return new Dictionary<string, object>
            {
                ["current"] = Current,
                ["latest"] = latest?.ToString(),
                ["available"] = latest != null && current != null && latest > current,
                ["releaseUrl"] = release?.ReleaseUrl.Length > 0 ? release.ReleaseUrl : null,
                ["downloadUrl"] = release?.DownloadUrl.Length > 0 ? release.DownloadUrl : null,
                ["checkedAt"] = release?.CheckedAt.ToString("o"),
                ["offline"] = offline
            };
        }

        static ReleaseInfo Cached()
        {
            if (!File.Exists(CachePath)) return null;
            try
            {
                return Json.Deserialize<ReleaseInfo>(File.ReadAllText(CachePath));
            }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException || error is IOException)
            {
                return null;
            }
        }

        static async Task<ReleaseInfo> FetchAsync()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/Project-Graphite/stagehand/releases/latest");
            request.Headers.UserAgent.ParseAdd("Stagehand/" + Current);
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using (var response = await Http.SendAsync(request))
            {
                var info = new ReleaseInfo { CheckedAt = DateTime.UtcNow };
                if (response.StatusCode == HttpStatusCode.NotFound) return info;
                response.EnsureSuccessStatusCode();
                var release = Json.Deserialize<Dictionary<string, object>>(await response.Content.ReadAsStringAsync());
                info.Tag = (string)release["tag_name"];
                var page = (string)release["html_url"];
                info.ReleaseUrl = page.StartsWith(Repository, StringComparison.Ordinal) ? page : "";
                var download = ((System.Collections.IEnumerable)release["assets"]).Cast<Dictionary<string, object>>()
                    .Where(asset => ((string)asset["name"]).StartsWith("Stagehand-Setup", StringComparison.OrdinalIgnoreCase))
                    .Select(asset => (string)asset["browser_download_url"]).FirstOrDefault(url => url.StartsWith(Repository, StringComparison.Ordinal));
                info.DownloadUrl = download ?? "";
                return info;
            }
        }

        static Version Parse(string text)
        {
            var match = Regex.Match(text, @"^v?(\d+(\.\d+){1,3})");
            return match.Success && Version.TryParse(match.Groups[1].Value, out var version) ? version : null;
        }
    }
}
