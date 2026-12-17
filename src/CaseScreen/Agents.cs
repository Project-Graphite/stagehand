using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Stagehand
{
    sealed class AgentSession
    {
        public string Agent = "", Title = "";
        public bool Waiting;
        public DateTime ActiveAt;
        public DateTime? Since;
    }

    sealed class AgentMonitor
    {
        static readonly TimeSpan Recent = TimeSpan.FromMinutes(30);
        const int TailBytes = 512 * 1024;
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        readonly Dictionary<string, string> codexFolders = new Dictionary<string, string>();
        readonly string home;

        public AgentMonitor(string home)
        {
            this.home = home;
        }

        public List<AgentSession> Read(bool claude, bool codex, int count)
        {
            var cutoff = DateTime.UtcNow - Recent;
            var sessions = new List<AgentSession>();
            if (claude) sessions.AddRange(RecentFiles(Path.Combine(home, ".claude", "projects"), false, cutoff).Select(ReadClaude));
            if (codex) sessions.AddRange(RecentFiles(Path.Combine(home, ".codex", "sessions"), true, cutoff).Select(ReadCodex));
            return sessions.Where(session => session != null && session.ActiveAt >= cutoff).OrderByDescending(session => session.ActiveAt).Take(count).ToList();
        }

        static IEnumerable<string> RecentFiles(string folder, bool nested, DateTime cutoff)
        {
            var root = new DirectoryInfo(folder);
            if (!root.Exists) return Enumerable.Empty<string>();
            var files = nested
                ? root.EnumerateFiles("*.jsonl", SearchOption.AllDirectories)
                : root.EnumerateDirectories().SelectMany(project => project.EnumerateFiles("*.jsonl", SearchOption.TopDirectoryOnly));
            return files.Where(file => file.LastWriteTimeUtc >= cutoff).Select(file => file.FullName).ToList();
        }

        static List<string> TailLines(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var start = Math.Max(0, stream.Length - TailBytes);
                stream.Seek(start, SeekOrigin.Begin);
                var bytes = new byte[stream.Length - start];
                var read = 0;
                while (read < bytes.Length)
                {
                    var got = stream.Read(bytes, read, bytes.Length - read);
                    if (got == 0) break;
                    read += got;
                }
                var lines = Encoding.UTF8.GetString(bytes, 0, read).Split('\n');
                return lines.Skip(start > 0 ? 1 : 0).Where(line => line.Trim().Length > 0).Reverse().ToList();
            }
        }

        Dictionary<string, object> Parse(string line)
        {
            try
            {
                return json.Deserialize<Dictionary<string, object>>(line);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        static string Text(Dictionary<string, object> entry, string key) => Field(entry, key) as string;

        static Dictionary<string, object> Child(Dictionary<string, object> entry, string key) => Field(entry, key) as Dictionary<string, object>;

        static object Field(Dictionary<string, object> entry, string key) => entry != null && entry.TryGetValue(key, out var value) ? value : null;

        static DateTime? Time(Dictionary<string, object> entry) =>
            DateTime.TryParse(Text(entry, "timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var time) ? time : (DateTime?)null;

        static string Leaf(string folder) => string.IsNullOrEmpty(folder) ? "" : Path.GetFileName(folder.TrimEnd('\\', '/'));

        static bool IsPrompt(Dictionary<string, object> message)
        {
            if (Field(message, "content") is string) return true;
            var parts = (Field(message, "content") as System.Collections.ArrayList)?.OfType<Dictionary<string, object>>().ToList();
            return parts != null && parts.Any(part => Text(part, "type") == "text") && parts.All(part => Text(part, "type") != "tool_result");
        }

        static bool Interrupted(Dictionary<string, object> message)
        {
            var content = Field(message, "content");
            var text = content as string ?? string.Join(" ", (content as System.Collections.ArrayList)?.OfType<Dictionary<string, object>>().Select(part => Text(part, "text")) ?? new string[0]);
            return text.Contains("[Request interrupted");
        }

        AgentSession ReadClaude(string path)
        {
            List<string> lines;
            try
            {
                lines = TailLines(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
            AgentSession session = null;
            string title = null;
            foreach (var line in lines)
            {
                if (session != null && title != null && (session.Waiting || session.Since != null)) break;
                var entry = Parse(line);
                var type = Text(entry, "type");
                if (type == "ai-title" && title == null) title = Text(entry, "aiTitle");
                if ((type != "user" && type != "assistant") || Field(entry, "isSidechain") is true) continue;
                var message = Child(entry, "message");
                if (session == null)
                {
                    var stop = Text(message, "stop_reason");
                    session = new AgentSession
                    {
                        Agent = "Claude Code", Title = Leaf(Text(entry, "cwd")), ActiveAt = Time(entry) ?? DateTime.MinValue,
                        Waiting = type == "assistant" ? stop != null && stop != "tool_use" : Interrupted(message)
                    };
                    if (session.Waiting) session.Since = session.ActiveAt;
                }
                else if (!session.Waiting && session.Since == null && type == "user" && IsPrompt(message)) session.Since = Time(entry);
            }
            if (session != null && !string.IsNullOrEmpty(title)) session.Title = title;
            return session;
        }

        string CodexFolder(string path)
        {
            if (codexFolders.TryGetValue(path, out var folder)) return folder;
            using (var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                folder = Text(Child(Parse(reader.ReadLine() ?? ""), "payload"), "cwd") ?? "";
            return codexFolders[path] = folder;
        }

        AgentSession ReadCodex(string path)
        {
            List<string> lines;
            string folder;
            try
            {
                lines = TailLines(path);
                folder = CodexFolder(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
            var session = new AgentSession { Agent = "Codex", Title = Leaf(folder) };
            foreach (var line in lines)
            {
                var entry = Parse(line);
                if (entry == null) continue;
                if (session.ActiveAt == DateTime.MinValue) session.ActiveAt = Time(entry) ?? DateTime.MinValue;
                var kind = Text(entry, "type") == "event_msg" ? Text(Child(entry, "payload"), "type") : null;
                if (kind != "task_started" && kind != "task_complete" && kind != "turn_aborted") continue;
                session.Waiting = kind != "task_started";
                session.Since = Time(entry);
                break;
            }
            return session.ActiveAt == DateTime.MinValue ? null : session;
        }
    }
}
