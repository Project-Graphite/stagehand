using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Stagehand
{
    sealed class SpotifyLyrics
    {
        public string Title = "";
        public string Artist = "";
        public string Source = "";
        public Dictionary<string, object> Lyrics = null;
        public string Json;
        static SpotifyLyrics held;

        public bool Matches(TrackInfo track) => SameTrack(Title, Artist, track);

        public static bool SameTrack(string title, string artist, TrackInfo track)
        {
            var simpleArtist = Simplify(artist);
            var trackArtist = Simplify(track.Artist);
            return track.Source == "Spotify" && Simplify(track.Title) == Simplify(title)
                   && trackArtist.Length > 0 && (simpleArtist.Contains(trackArtist) || trackArtist.Contains(simpleArtist));
        }

        static string Simplify(string text) => new string((text ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());

        public static void Listen(Action<SpotifyLyrics> received)
        {
            var listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:47820/");
            try
            {
                listener.Start();
            }
            catch (HttpListenerException error)
            {
                Log.Write("spotify lyrics: " + error.Message);
                return;
            }
            new Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        Serve(listener.GetContext(), received);
                    }
                    catch (Exception error)
                    {
                        Log.Write("spotify lyrics: " + error);
                        Thread.Sleep(1000);
                    }
                }
            }) { IsBackground = true, Name = "spotify lyrics" }.Start();
        }

        static void Serve(HttpListenerContext context, Action<SpotifyLyrics> received)
        {
            var request = context.Request;
            var fromSpotify = request.Headers["Origin"] == "https://xpui.app.spotify.com";
            var fromStagehand = request.Headers["Origin"] == null;
            var path = request.Url.AbsolutePath;
            var deferred = false;
            context.Response.StatusCode = 404;
            try
            {
                if (request.HttpMethod == "POST" && fromSpotify && path == "/spotify-lyrics")
                {
                    var body = Body(request);
                    var lyrics = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<SpotifyLyrics>(body);
                    lyrics.Json = body;
                    held = lyrics;
                    received(lyrics);
                    context.Response.StatusCode = 204;
                }
                else if (request.HttpMethod == "POST" && fromSpotify && path == "/spotify-state")
                {
                    context.Response.AddHeader("Access-Control-Allow-Origin", "https://xpui.app.spotify.com");
                    Reply(context.Response, SpotifyRemote.Accept(Body(request), held));
                }
                else if (request.HttpMethod == "GET" && fromStagehand && path == "/spotify-remote") Reply(context.Response, SpotifyRemote.Current());
                else if (request.HttpMethod == "GET" && fromSpotify && path == "/spotify-requests")
                {
                    context.Response.AddHeader("Access-Control-Allow-Origin", "https://xpui.app.spotify.com");
                    SpotifyRequests.Poll(Later(context.Response));
                    deferred = true;
                }
                else if (request.HttpMethod == "POST" && fromSpotify && path == "/spotify-result")
                {
                    SpotifyRequests.Result(Body(request));
                    context.Response.StatusCode = 204;
                }
                else if (request.HttpMethod == "POST" && fromStagehand && path == "/spotify-request")
                {
                    SpotifyRequests.Ask(Body(request), Later(context.Response));
                    deferred = true;
                }
                else if (request.HttpMethod == "GET" && fromStagehand && path == "/shortcuts") Reply(context.Response, new JavaScriptSerializer().Serialize(Routines.State()));
                else if (request.HttpMethod == "POST" && fromStagehand && (path == "/shortcut" || path == "/viewing"))
                {
                    var answer = Later(context.Response);
                    (path == "/viewing" ? Routines.View(Body(request)) : Routines.Press(Body(request))).ContinueWith(done => answer(new JavaScriptSerializer().Serialize(done.IsFaulted ? new Dictionary<string, object> { ["Error"] = done.Exception.GetBaseException().Message } : done.Result)));
                    deferred = true;
                }
                else if (request.HttpMethod == "POST" && fromStagehand && path == "/preview")
                {
                    LivePreview.Apply(Body(request));
                    context.Response.StatusCode = 204;
                }
                else if (request.HttpMethod == "POST" && fromStagehand && path == "/spotify-command")
                {
                    SpotifyRemote.Command(Body(request));
                    context.Response.StatusCode = 204;
                }
            }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException)
            {
                context.Response.StatusCode = 400;
            }
            finally
            {
                if (!deferred) context.Response.Close();
            }
        }

        static Action<string> Later(HttpListenerResponse response) => json =>
        {
            try
            {
                Reply(response, json);
                response.Close();
            }
            catch (Exception error) when (error is HttpListenerException || error is IOException || error is InvalidOperationException)
            {
                Log.Write("spotify request: " + error.Message);
                response.Abort();
            }
        };

        static string Body(HttpListenerRequest request)
        {
            if (request.ContentLength64 < 0 || request.ContentLength64 > 4 << 20) throw new ArgumentException("The request body is too large.");
            using (var reader = new StreamReader(request.InputStream, Encoding.UTF8)) return reader.ReadToEnd();
        }

        static void Reply(HttpListenerResponse response, string json)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            response.StatusCode = 200;
            response.ContentType = "application/json";
            response.OutputStream.Write(bytes, 0, bytes.Length);
        }
    }
}
