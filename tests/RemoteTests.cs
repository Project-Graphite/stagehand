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

            Runner.Add("remote: input sent by an app ends everything off only while nobody views the PC from elsewhere", () =>
            {
                Check.True(!MonitorsOff.Ignores(false, true, false), "input from an app was ignored without a viewer");
                Check.True(MonitorsOff.Ignores(true, true, false), "input from an app counted as someone at the PC");
                Check.True(!MonitorsOff.Ignores(true, false, false), "a real key or mouse move was ignored");
                Check.True(MonitorsOff.Ignores(false, false, true) && MonitorsOff.Ignores(true, false, true), "an empty mouse report counted as input");
            });

            Runner.Add("remote: a viewing time is 0 to 60 whole seconds", () =>
            {
                Check.Equal(System.TimeSpan.FromSeconds(30), Routines.ViewingTime("30"), "time");
                Check.Equal(System.TimeSpan.Zero, Routines.ViewingTime("0"), "end");
                foreach (var wrong in new[] { "", "-1", "61", "1.5", "soon" })
                {
                    var refused = false;
                    try
                    {
                        Routines.ViewingTime(wrong);
                    }
                    catch (System.ArgumentException)
                    {
                        refused = true;
                    }
                    Check.True(refused, "accepted " + wrong);
                }
            });
        }
    }
}
