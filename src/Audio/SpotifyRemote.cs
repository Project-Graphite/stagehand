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
        public string Uri = "";
        public string Uid = "";
    }

    sealed class SpotifyRemote
    {
        const double StaleSeconds = 6;
        static readonly object Gate = new object();
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static readonly List<string> Pending = new List<string>();
        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        static SpotifyRemote latest;
        static DateTime receivedAt = DateTime.MinValue;

        public string Title = "";
        public string Artist = "";
        public bool Liked = false;
        public bool Playing = false;
        public double Position = 0;
        public double At = 0;
        public int Api = 0;
        public string Uri = "";
        public double Volume = 0;
        public List<string> SavedIn = new List<string>();
        public List<SpotifyQueued> Queue = new List<SpotifyQueued>();

        public static double? PositionSeconds(TrackInfo track)
        {
            lock (Gate)
            {
                if (latest == null || latest.At == 0 || (DateTime.UtcNow - receivedAt).TotalSeconds >= StaleSeconds || !SpotifyLyrics.SameTrack(latest.Title, latest.Artist, track)) return null;
                return (latest.Position + (latest.Playing ? (DateTime.UtcNow - Epoch).TotalMilliseconds - latest.At : 0)) / 1000;
            }
        }

        public static string Accept(string body, SpotifyLyrics held)
        {
            var state = Json.Deserialize<SpotifyRemote>(body);
            lock (Gate)
            {
                latest = state;
                receivedAt = DateTime.UtcNow;
                if (Pending.Count > 0) state.Liked = Pending[Pending.Count - 1] == "like";
                var reply = Json.Serialize(new Dictionary<string, object> { ["commands"] = Pending.ToArray(), ["lyrics"] = held != null && held.Title == state.Title && held.Artist == state.Artist });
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
