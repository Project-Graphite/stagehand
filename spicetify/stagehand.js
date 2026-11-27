(function stagehand() {
  if (!Spicetify.Player?.addEventListener || !Spicetify.CosmosAsync) {
    setTimeout(stagehand, 300);
    return;
  }

  const stamp = ms => {
    const seconds = ms / 1000;
    return `[${String(Math.floor(seconds / 60)).padStart(2, "0")}:${(seconds % 60).toFixed(2).padStart(5, "0")}]`;
  };

  let current = null;

  const post = () => {
    if (current) fetch("http://localhost:47820/spotify-lyrics", { method: "POST", mode: "no-cors", body: JSON.stringify(current) });
  };

  const load = async () => {
    current = null;
    const item = Spicetify.Player.data?.item;
    if (!item?.uri?.startsWith("spotify:track:")) return;
    let body;
    try {
      body = await Spicetify.CosmosAsync.get(`https://spclient.wg.spotify.com/color-lyrics/v2/track/${item.uri.split(":")[2]}?format=json&vocalRemoval=false&market=from_token`);
    } catch {
      return;
    }
    const lyrics = body?.lyrics;
    if (Spicetify.Player.data?.item?.uri !== item.uri || !lyrics?.lines?.length || lyrics.syncType === "UNSYNCED") return;
    current = {
      Title: item.name,
      Artist: item.artists.map(artist => artist.name).join(", "),
      Lrc: lyrics.lines.map(line => stamp(Number(line.startTimeMs)) + line.words.replace(/^♪$/, "")).join("\n")
    };
    post();
  };

  const cover = uri => (uri?.startsWith("spotify:image:") ? `https://i.scdn.co/image/${uri.split(":")[2]}` : "");

  const syncRemote = async () => {
    const item = Spicetify.Player.data?.item;
    if (!item?.uri?.startsWith("spotify:track:")) return;
    const state = {
      Title: item.name,
      Artist: item.artists.map(artist => artist.name).join(", "),
      Liked: Spicetify.Player.getHeart(),
      Queue: (Spicetify.Queue?.nextTracks ?? [])
        .map(entry => entry.contextTrack)
        .filter(track => track?.uri?.startsWith("spotify:track:"))
        .slice(0, 4)
        .map(track => ({ Title: track.metadata.title, Artist: track.metadata.artist_name, Cover: cover(track.metadata.image_small_url ?? track.metadata.image_url) }))
    };
    let reply;
    try {
      reply = await (await fetch("http://localhost:47820/spotify-state", { method: "POST", body: JSON.stringify(state) })).json();
    } catch {
      return;
    }
    for (const command of reply.commands) {
      if (Spicetify.Player.getHeart() !== (command === "like")) Spicetify.Player.toggleHeart();
    }
    if (reply.commands.length) setTimeout(syncRemote, 500);
  };

  Spicetify.Player.addEventListener("songchange", load);
  Spicetify.Player.addEventListener("songchange", syncRemote);
  setInterval(post, 10000);
  setInterval(syncRemote, 2000);
  load();
})();
