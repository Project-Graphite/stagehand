using System;
using System.IO;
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
        public string Lrc = "";

        public bool Matches(TrackInfo track) => SameTrack(Title, Artist, track);

        public static bool SameTrack(string title, string artist, TrackInfo track)
        {
            var simpleArtist = LyricsProvider.Simplify(artist);
            var trackArtist = LyricsProvider.Simplify(track.Artist);
            return track.Source == "Spotify" && LyricsProvider.Simplify(track.Title) == LyricsProvider.Simplify(title)
                   && trackArtist.Length > 0 && (simpleArtist.Contains(trackArtist) || trackArtist.Contains(simpleArtist));
        }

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
            context.Response.StatusCode = 404;
            try
            {
                if (request.HttpMethod == "POST" && fromSpotify && path == "/spotify-lyrics")
                {
                    received(new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<SpotifyLyrics>(Body(request)));
                    context.Response.StatusCode = 204;
                }
                else if (request.HttpMethod == "POST" && fromSpotify && path == "/spotify-state")
                {
                    context.Response.AddHeader("Access-Control-Allow-Origin", "https://xpui.app.spotify.com");
                    Reply(context.Response, SpotifyRemote.Accept(Body(request)));
                }
                else if (request.HttpMethod == "GET" && fromStagehand && path == "/spotify-remote") Reply(context.Response, SpotifyRemote.Current());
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
                context.Response.Close();
            }
        }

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
