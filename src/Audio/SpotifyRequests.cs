using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Stagehand
{
    static class SpotifyRequests
    {
        static readonly TimeSpan Patience = TimeSpan.FromSeconds(12);
        static readonly TimeSpan Hold = TimeSpan.FromSeconds(25);
        static readonly object Gate = new object();
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly List<Dictionary<string, object>> Queued = new List<Dictionary<string, object>>();
        static readonly Dictionary<int, Action<string>> Asked = new Dictionary<int, Action<string>>();
        static Action<string> poller;
        static int last;

        public static void Ask(string body, Action<string> answer)
        {
            var request = Json.Deserialize<Dictionary<string, object>>(body);
            if (request == null || !request.ContainsKey("Name")) throw new ArgumentException("A request needs a name.");
            int id;
            lock (Gate)
            {
                id = ++last;
                request["Id"] = id;
                Asked[id] = answer;
                Queued.Add(request);
            }
            Deliver();
            Task.Delay(Patience).ContinueWith(_ => Finish(id, Json.Serialize(new Dictionary<string, object> { ["Error"] = "Spotify did not answer" })));
        }

        public static void Poll(Action<string> answer)
        {
            Action<string> earlier;
            lock (Gate)
            {
                earlier = poller;
                poller = answer;
            }
            earlier?.Invoke("[]");
            Deliver();
            Task.Delay(Hold).ContinueWith(_ =>
            {
                lock (Gate)
                {
                    if (poller != answer) return;
                    poller = null;
                }
                answer("[]");
            });
        }

        public static void Result(string body) => Finish(Convert.ToInt32(Json.Deserialize<Dictionary<string, object>>(body)["Id"]), body);

        static void Deliver()
        {
            Action<string> answer;
            string batch;
            lock (Gate)
            {
                if (poller == null || Queued.Count == 0) return;
                answer = poller;
                poller = null;
                batch = Json.Serialize(Queued);
                Queued.Clear();
            }
            answer(batch);
        }

        static void Finish(int id, string result)
        {
            Action<string> answer;
            lock (Gate)
            {
                if (!Asked.TryGetValue(id, out answer)) return;
                Asked.Remove(id);
                Queued.RemoveAll(request => (int)request["Id"] == id);
            }
            answer(result);
        }
    }
}
