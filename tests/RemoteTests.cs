using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Stagehand.Tests
{
    static class RemoteTests
    {
        public static void Register()
        {
            Runner.Add("remote: a request reaches the extension and its answer reaches the asker", () =>
            {
                string batch = null, answered = null;
                SpotifyRequests.Poll(json => batch = json);
                SpotifyRequests.Ask("{\"Name\":\"search\",\"Text\":\"rain\"}", json => answered = json);
                var request = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(batch)[0];
                Check.Equal("search", (string)request["Name"], "name");
                Check.Equal<string>(null, answered, "answer before the result");
                var result = "{\"Id\":" + request["Id"] + ",\"Items\":[]}";
                SpotifyRequests.Result(result);
                Check.Equal(result, answered, "answer");
            });

            Runner.Add("remote: a request waits for the next poll", () =>
            {
                string batch = null;
                SpotifyRequests.Ask("{\"Name\":\"queue\"}", json => { });
                SpotifyRequests.Poll(json => batch = json);
                Check.True(batch.Contains("queue"), "the queued request was not handed over");
            });

            Runner.Add("remote: the state keeps the new fields", () =>
            {
                SpotifyRemote.Accept("{\"Title\":\"One\",\"Artist\":\"Two\",\"Api\":2,\"Uri\":\"spotify:track:x\",\"Volume\":40,\"Queue\":[{\"Title\":\"Next\",\"Uri\":\"spotify:track:y\",\"Uid\":\"u\"}]}", null);
                var state = SpotifyRemote.Current();
                Check.True(state.Contains("\"Api\":2") && state.Contains("\"Uid\":\"u\"") && state.Contains("\"Volume\":40"), state);
            });

            Runner.Add("remote: the state names the playlists the song is in", () =>
            {
                SpotifyRemote.Accept("{\"Title\":\"One\",\"Artist\":\"Two\",\"Api\":3,\"SavedIn\":[\"Rain\",\"Trash Taste\"]}", null);
                var state = SpotifyRemote.Current();
                Check.True(state.Contains("\"SavedIn\":[\"Rain\",\"Trash Taste\"]"), state);
            });

            Runner.Add("remote: only Stagehand's own shortcuts can be pressed", () =>
            {
                var refused = false;
                try
                {
                    Routines.Press("shutdown");
                }
                catch (System.ArgumentException)
                {
                    refused = true;
                }
                Check.True(refused, "an unknown shortcut was accepted");
            });
        }
    }
}
