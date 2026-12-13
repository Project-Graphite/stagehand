(function stagehand() {
  if (!Spicetify.Player?.addEventListener || !Spicetify.CosmosAsync || !Spicetify.Platform?.PlayerAPI?._contextPlayer) {
    setTimeout(stagehand, 300);
    return;
  }

  const agent = "http://localhost:47820";
  const player = Spicetify.Platform.PlayerAPI;
  const playingItem = () => Spicetify.Player.data?.item;
  const named = item => ({ Title: item.name, Artist: (item.artists ?? []).map(artist => artist.name).join(", ") });
  const wait = ms => new Promise(resolve => setTimeout(resolve, ms));

  let current = null;
  let loading;

  const post = () => {
    if (current) fetch(`${agent}/spotify-lyrics`, { method: "POST", mode: "no-cors", body: JSON.stringify(current) });
  };

  const fromSpicyLyrics = async id => {
    const stores = (await caches.keys()).filter(name => name.startsWith("SpicyLyrics_LyricsStore"));
    if (!stores.length) return undefined;
    for (const name of stores) {
      const entry = await (await caches.open(name)).match(`/${id}`);
      const lyrics = entry && (await entry.json()).Content;
      if (lyrics?.Type) return lyrics;
    }
    return null;
  };

  const fromSpotify = async id => {
    let body;
    try {
      body = await Spicetify.CosmosAsync.get(`https://spclient.wg.spotify.com/color-lyrics/v2/track/${id}?format=json&vocalRemoval=false&market=from_token`);
    } catch {
      return null;
    }
    const lines = body?.lyrics?.lines ?? [];
    const sung = line => line.words.trim() && line.words.trim() !== "♪";
    if (!lines.some(sung)) return null;
    if (body.lyrics.syncType === "UNSYNCED") return { Type: "Static", Lines: lines.filter(sung).map(line => ({ Text: line.words })) };
    const starts = lines.map(line => Number(line.startTimeMs) / 1000);
    return {
      Type: "Line",
      Content: lines.flatMap((line, index) =>
        sung(line) ? [{ Type: "Vocal", OppositeAligned: false, Text: line.words, StartTime: starts[index], EndTime: starts[index + 1] ?? Spicetify.Player.getDuration() / 1000 }] : []
      )
    };
  };

  const load = async () => {
    current = null;
    const item = playingItem();
    loading = item?.uri;
    if (!item) return;
    const stale = () => playingItem()?.uri !== item.uri;
    const send = (lyrics, source) => {
      current = { ...named(item), Source: source, Lyrics: lyrics };
      post();
    };
    if (!item.uri.startsWith("spotify:track:")) return send(null, "");
    const id = item.uri.split(":")[2];
    const spotify = fromSpotify(id);
    for (let attempt = 0; attempt < 40; attempt++) {
      const spicy = await fromSpicyLyrics(id);
      if (stale()) return;
      if (spicy) return send(spicy, "Spicy Lyrics");
      if (spicy === undefined || attempt === 6) {
        const lyrics = await spotify;
        if (stale()) return;
        send(lyrics, "Spotify");
        if (spicy === undefined) return;
      }
      await wait(500);
      if (stale()) return;
    }
  };

  const cover = uri => (uri?.startsWith("spotify:image:") ? `https://i.scdn.co/image/${uri.split(":")[2]}` : "");

  let held = null;
  let raw = null;
  let movedAt = 0;
  let freshRun = 0;
  let onState = false;
  let sent = null;

  const sample = async () => {
    const asked = Date.now();
    const { position } = await player._contextPlayer.getPositionState({});
    const at = asked + (Date.now() - asked) / 2;
    const value = Number(position);
    const playing = Spicetify.Player.isPlaying();
    const uri = playingItem()?.uri;
    const state = player._state;
    if (value !== raw || !playing) {
      freshRun = value !== raw && at - movedAt <= 500 ? freshRun + 1 : 0;
      movedAt = at;
      raw = value;
    }
    if (playing && at - movedAt > 500) onState = true;
    else if (freshRun >= 3) onState = false;
    if (state && !playing) held = { position: state.positionAsOfTimestamp, at, uri, playing };
    else if (state && (onState || Spicetify.Platform.PlaybackAPI?._isLocal === false)) held = { position: state.positionAsOfTimestamp, at: state.timestamp, uri, playing };
    else if (!held || held.position !== value || held.uri !== uri || !held.playing) held = { position: value, at, uri, playing };
  };

  const syncRemote = async () => {
    const item = playingItem();
    if (!item || !held) return;
    sent = held;
    const state = {
      ...named(item),
      Playing: held.playing,
      Position: held.position,
      At: held.at,
      Liked: Spicetify.Player.getHeart(),
      Queue: (Spicetify.Queue?.nextTracks ?? [])
        .map(entry => entry.contextTrack)
        .filter(track => track?.uri?.startsWith("spotify:track:"))
        .slice(0, 4)
        .map(track => ({ Title: track.metadata.title, Artist: track.metadata.artist_name, Cover: cover(track.metadata.image_small_url ?? track.metadata.image_url) }))
    };
    let reply;
    try {
      reply = await (await fetch(`${agent}/spotify-state`, { method: "POST", body: JSON.stringify(state) })).json();
    } catch {
      return;
    }
    if (!reply.lyrics && current) post();
    else if (!reply.lyrics && loading !== item.uri) load();
    for (const command of reply.commands) {
      if (Spicetify.Player.getHeart() !== (command === "like")) Spicetify.Player.toggleHeart();
    }
    if (reply.commands.length) setTimeout(syncRemote, 500);
  };

  const origin = point => (point.playing ? point.position - point.at : point.position);

  const follow = async () => {
    try {
      await sample();
      if (!sent || sent.uri !== held.uri || sent.playing !== held.playing || Math.abs(origin(held) - origin(sent)) > 300) syncRemote();
    } catch (error) {
      console.warn("Stagehand: position sample failed", error);
    }
    setTimeout(follow, 250);
  };

  Spicetify.Player.addEventListener("songchange", load);
  setInterval(syncRemote, 1000);
  load();
  follow();
})();
