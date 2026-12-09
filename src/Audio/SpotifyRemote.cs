using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Stagehand
{
    sealed class SpotifyQueued
    {
        public string Title = "";
        public string Artist = "";
        public string Cover = "";
    }

    sealed class SpotifyRemote
    {
        const double StaleSeconds = 6;
        static readonly object Gate = new object();
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static readonly List<string> Pending = new List<string>();
        static SpotifyRemote latest;
        static DateTime receivedAt = DateTime.MinValue;

        public string Title = "";
        public string Artist = "";
        public bool Liked = false;
        public List<SpotifyQueued> Queue = new List<SpotifyQueued>();

        public static string Accept(string body)
        {
            var state = Json.Deserialize<SpotifyRemote>(body);
            lock (Gate)
            {
                latest = state;
                receivedAt = DateTime.UtcNow;
                if (Pending.Count > 0) state.Liked = Pending[Pending.Count - 1] == "like";
                var reply = Json.Serialize(new Dictionary<string, object> { ["commands"] = Pending.ToArray() });
                Pending.Clear();
                return reply;
            }
        }

        public static string Current()
        {
            lock (Gate) return Json.Serialize((DateTime.UtcNow - receivedAt).TotalSeconds < StaleSeconds ? latest : null);
        }

        public static void Command(string name)
        {
            if (name != "like" && name != "unlike") throw new ArgumentException("Unknown command " + name);
            lock (Gate)
            {
                Pending.Clear();
                Pending.Add(name);
            }
        }
    }
}
