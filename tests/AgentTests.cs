using System;
using System.IO;
using System.Linq;

namespace Stagehand.Tests
{
    static class AgentTests
    {
        static void Add(string name, Action body) => Runner.Add("agents: " + name, body);

        static string Stamp(int minutesAgo) => DateTime.UtcNow.AddMinutes(-minutesAgo).ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");

        static string Home()
        {
            var home = Path.Combine(Path.GetTempPath(), "stagehand-agents-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(home);
            return home;
        }

        static void Claude(string home, string name, params string[] lines)
        {
            var folder = Path.Combine(home, ".claude", "projects", "c--work");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, name + ".jsonl"), lines.Select(line => line.Replace('\'', '"')));
        }

        static void Codex(string home, string name, params string[] lines)
        {
            var folder = Path.Combine(home, ".codex", "sessions", "2026", "12", "18");
            Directory.CreateDirectory(folder);
            File.WriteAllLines(Path.Combine(folder, "rollout-" + name + ".jsonl"), lines.Select(line => line.Replace('\'', '"')));
        }

        static void Run(Action<string> body)
        {
            var home = Home();
            try
            {
                body(home);
            }
            finally
            {
                Directory.Delete(home, true);
            }
        }

        public static void Register()
        {
            Add("a Claude Code turn that ended waits for you and uses the session title", () => Run(home =>
            {
                Claude(home, "done",
                    "{'type':'ai-title','aiTitle':'Fix the weather tile'}",
                    "{'type':'user','isSidechain':false,'cwd':'C:\\\\work\\\\stagehand','timestamp':'" + Stamp(6) + "','message':{'role':'user','content':'fix it'}}",
                    "{'type':'assistant','isSidechain':false,'cwd':'C:\\\\work\\\\stagehand','timestamp':'" + Stamp(4) + "','message':{'role':'assistant','stop_reason':'end_turn','content':[{'type':'text','text':'Done'}]}}",
                    "{'type':'last-prompt','lastPrompt':'fix it'}");
                var session = new AgentMonitor(home).Read(true, true, 3).Single();
                Check.Equal("Claude Code", session.Agent, "agent");
                Check.Equal("Fix the weather tile", session.Title, "title");
                Check.True(session.Waiting, "waiting for you");
            }));

            Add("a Claude Code turn running a tool is working since its prompt", () => Run(home =>
            {
                Claude(home, "busy",
                    "{'type':'user','isSidechain':false,'cwd':'C:\\\\work\\\\stagehand','timestamp':'" + Stamp(9) + "','message':{'role':'user','content':[{'type':'text','text':'build it'}]}}",
                    "{'type':'assistant','isSidechain':false,'cwd':'C:\\\\work\\\\stagehand','timestamp':'" + Stamp(8) + "','message':{'role':'assistant','stop_reason':'tool_use','content':[]}}",
                    "{'type':'user','isSidechain':false,'cwd':'C:\\\\work\\\\stagehand','timestamp':'" + Stamp(1) + "','message':{'role':'user','content':[{'type':'tool_result','content':'ok'}]}}",
                    "{'type':'assistant','isSidechain':true,'cwd':'C:\\\\work\\\\stagehand','timestamp':'" + Stamp(0) + "','message':{'role':'assistant','stop_reason':'end_turn','content':[]}}");
                var session = new AgentMonitor(home).Read(true, true, 3).Single();
                Check.Equal("stagehand", session.Title, "the folder names a session without a title");
                Check.True(!session.Waiting, "working");
                Check.Near(9, (DateTime.UtcNow - session.Since.Value).TotalMinutes, 0.1, "minutes since the prompt");
            }));

            Add("an interrupted Claude Code turn waits for you", () => Run(home =>
            {
                Claude(home, "stopped",
                    "{'type':'user','isSidechain':false,'cwd':'C:\\\\work','timestamp':'" + Stamp(2) + "','message':{'role':'user','content':[{'type':'text','text':'[Request interrupted by user]'}]}}");
                Check.True(new AgentMonitor(home).Read(true, true, 3).Single().Waiting, "waiting for you");
            }));

            Add("Codex sessions follow their last task event and the newest come first", () => Run(home =>
            {
                Codex(home, "a",
                    "{'timestamp':'" + Stamp(20) + "','type':'session_meta','payload':{'cwd':'C:\\\\work\\\\graphite'}}",
                    "{'timestamp':'" + Stamp(5) + "','type':'event_msg','payload':{'type':'task_started'}}",
                    "{'timestamp':'" + Stamp(3) + "','type':'event_msg','payload':{'type':'token_count'}}");
                Codex(home, "b",
                    "{'timestamp':'" + Stamp(20) + "','type':'session_meta','payload':{'cwd':'C:\\\\work\\\\duet'}}",
                    "{'timestamp':'" + Stamp(4) + "','type':'event_msg','payload':{'type':'task_started'}}",
                    "{'timestamp':'" + Stamp(2) + "','type':'event_msg','payload':{'type':'task_complete'}}");
                var sessions = new AgentMonitor(home).Read(true, true, 3);
                Check.Equal("duet|graphite", string.Join("|", sessions.Select(session => session.Title)), "newest first");
                Check.True(sessions[0].Waiting, "a finished task waits for you");
                Check.True(!sessions[1].Waiting, "a started task is working");
            }));

            Add("sessions older than half an hour and switched-off agents are left out", () => Run(home =>
            {
                Codex(home, "old",
                    "{'timestamp':'" + Stamp(90) + "','type':'session_meta','payload':{'cwd':'C:\\\\work'}}",
                    "{'timestamp':'" + Stamp(45) + "','type':'event_msg','payload':{'type':'task_complete'}}");
                Claude(home, "new",
                    "{'type':'user','isSidechain':false,'cwd':'C:\\\\work','timestamp':'" + Stamp(1) + "','message':{'role':'user','content':'hi'}}");
                Check.Equal(1, new AgentMonitor(home).Read(true, true, 3).Count, "only the recent session");
                Check.Equal(0, new AgentMonitor(home).Read(false, true, 3).Count, "Claude Code switched off");
            }));
        }
    }
}
