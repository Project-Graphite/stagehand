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

  const cover = source => {
    if (source?.startsWith("spotify:image:")) return `https://i.scdn.co/image/${source.split(":")[2]}`;
    if (source?.startsWith("spotify:mosaic:")) return `https://mosaic.scdn.co/300/${source.split(":").slice(2).join("")}`;
    return source?.startsWith("https://") ? source : "";
  };

  let held = null;
  let raw = null;
  let movedAt = 0;
  let freshRun = 0;
  let onState = false;
  let sent = null;
  let saved = { names: [] };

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
      Api: 3,
      Uri: item.uri,
      SavedIn: saved.uri === item.uri ? saved.names : [],
      Volume: Math.round(Math.max(0, Spicetify.Player.getVolume()) * 100),
      Queue: (Spicetify.Queue?.nextTracks ?? [])
        .map(entry => entry.contextTrack)
        .filter(track => track?.uri?.startsWith("spotify:track:"))
        .slice(0, 4)
        .map(track => ({ Title: track.metadata.title, Artist: track.metadata.artist_name, Cover: cover(track.metadata.image_small_url ?? track.metadata.image_url), Uri: track.uri, Uid: track.uid }))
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

  const platform = Spicetify.Platform;
  const page = 100;
  const hashes = {
    searchDesktop: "dd4baf2c2759133c5422531bda654eadd8363589991778e0496abb8b9d9a40bc",
    getAlbum: "0b6ce3511e1b02e4a40fa95440f992acbe85080eb308af9194322d708fc1914f",
    queryArtistOverview: "eafb1620d783ece118e72fbfede2b0064483e029d3c1aafafa1c2de0e25a89e7"
  };

  const graph = async (name, variables) => {
    const definition = Spicetify.GraphQL.Definitions[name] ?? { name, operation: "query", sha256Hash: hashes[name], value: null };
    const reply = await Spicetify.GraphQL.Request(definition, variables);
    if (!reply.data) throw new Error(reply.errors?.[0]?.message ?? "Spotify did not answer");
    return reply.data;
  };

  const until = async (done, problem) => {
    for (let attempt = 0; attempt < 50; attempt++) {
      if (await done()) return;
      await wait(100);
    }
    throw new Error(problem);
  };

  const picture = images => cover(images?.[0]?.url);
  const artists = list => (list ?? []).map(artist => artist.name ?? artist.profile?.name).join(", ");
  const listed = (kind, uri, title, sub, image, uid) => ({ Kind: kind, Uri: uri, Uid: uid ?? "", Title: title ?? "", Sub: sub ?? "", Cover: image ?? "" });
  const song = track => listed("track", track.uri, track.name, artists(track.artists), picture(track.album?.images ?? track.images), track.uid);
  const found = {
    track: data => listed("track", data.uri, data.name, artists(data.artists?.items), picture(data.albumOfTrack?.coverArt?.sources)),
    artist: data => listed("artist", data.uri, data.profile?.name, "Artist", picture(data.visuals?.avatarImage?.sources)),
    album: data => listed("album", data.uri, data.name, artists(data.artists?.items), picture(data.coverArt?.sources)),
    playlist: data => listed("playlist", data.uri, data.name, data.ownerV2?.data?.name, picture(data.images?.items?.[0]?.sources))
  };
  const paged = (items, offset, total) => ({ Items: items, Next: offset + page < total ? offset + page : 0 });

  const library = kind => async ({ Offset = 0 }) => {
    const body = await platform.LibraryAPI.getContents({ offset: Offset, limit: page, flattenTree: true, filters: [platform.LibraryAPI.getContentsPrimaryFilterId(kind)] });
    const items = body.items
      .filter(entry => entry.type !== "folder")
      .map(entry => listed(entry.type === "liked-songs" ? "playlist" : entry.type, entry.uri, entry.name, artists(entry.artists), picture(entry.images)));
    return paged(items, Offset, body.totalLength);
  };

  const liked = async ({ Offset = 0 }) => {
    const body = await platform.LibraryAPI.getTracks({ offset: Offset, limit: page });
    return { Title: "Liked songs", Play: "spotify:collection:tracks", ...paged(body.items.map(song), Offset, body.totalLength) };
  };

  const opened = {
    playlist: async (uri, offset) => {
      const [header, body] = await Promise.all([platform.PlaylistAPI.getMetadata(uri), platform.PlaylistAPI.getContents(uri, { offset, limit: page })]);
      return { Title: header.name, Play: uri, ...paged(body.items.filter(entry => entry.type === "track").map(song), offset, body.totalLength) };
    },
    album: async uri => {
      const { albumUnion: album } = await graph("getAlbum", { uri, locale: "", offset: 0, limit: page });
      const image = picture(album.coverArt?.sources);
      const items = album.tracksV2.items.map(({ uid, track }) => listed("track", track.uri, track.name, artists(track.artists?.items), image, uid));
      return { Title: album.name, Play: uri, Items: items };
    },
    artist: async uri => {
      const { artistUnion: artist } = await graph("queryArtistOverview", { uri, locale: "", preReleaseV2: false, includeMusicVideoPreviews: false });
      const top = (artist.discography.topTracks?.items ?? []).map(({ track }) => found.track(track));
      const releases = [...(artist.discography.albums?.items ?? []), ...(artist.discography.singles?.items ?? [])]
        .map(entry => entry.releases.items[0])
        .map(release => listed("album", release.uri, release.name, String(release.date?.year ?? ""), picture(release.coverArt?.sources)));
      return { Title: artist.profile.name, Play: uri, Items: [...top, ...releases] };
    }
  };

  const playlistsAround = async (uri, wanted) => {
    const body = await platform.CurationAPI.getCurationContexts({ curatedItemUri: uri, flatten: true, offset: 0, limit: page, ...wanted });
    return { ...body, items: body.items.filter(entry => entry?.type === "playlist") };
  };
  const holding = async uri => (await playlistsAround(uri, { curationStateFilter: 1 })).items;
  const isLiked = uri => uri.includes(":collection");

  const findSaved = async () => {
    const uri = playingItem()?.uri;
    if (!uri?.startsWith("spotify:track:")) return;
    saved = { uri, names: (await holding(uri)).filter(entry => !isLiked(entry.uri)).map(entry => entry.name) };
    syncRemote();
  };

  const queued = async () => {
    const { queued: added = [], nextUp = [] } = await platform.PlayerAPI.getQueue();
    return [...added, ...nextUp].filter(track => track.uri?.startsWith("spotify:track:"));
  };

  const said = text => ({ Say: text });

  const playing = async (context, start, done) => {
    await player.play(context, {}, start);
    await until(() => !player.getState().isPaused && done(player.getState()), "Spotify did not start it");
    return said(`Playing ${player.getState().item.name}`);
  };

  const playUri = uri => {
    const before = player.getState().item?.uri;
    return playing({ uri }, {}, state => state.context?.uri === uri || state.item?.uri !== before || uri === "spotify:collection:tracks");
  };

  const requests = {
    queue: async () => ({ Items: (await queued()).slice(0, page).map(song) }),
    playlists: library("playlist"),
    albums: library("album"),
    artists: library("artist"),
    liked,
    recent: async () => ({ Items: (await platform.PlayHistoryAPI.getContents()).items.filter(entry => entry.uri.startsWith("spotify:track:")).map(song) }),
    open: ({ Uri, Offset = 0 }) => (isLiked(Uri) ? liked({ Offset }) : opened[Uri.split(":").at(-2)](Uri, Offset)),
    search: async ({ Text }) => {
      const { searchV2: result } = await graph("searchDesktop", {
        searchTerm: Text,
        offset: 0,
        limit: 10,
        numberOfTopResults: 5,
        includeAudiobooks: true,
        includeArtistHasConcertsField: false,
        includePreReleases: true,
        includeAlbumPreReleases: false,
        includeAuthors: false,
        includeEpisodeContentRatingsV2: false
      });
      return {
        Items: [
          ...(result.tracksV2?.items ?? []).map(entry => found.track(entry.item.data)),
          ...(result.artists?.items ?? []).map(entry => found.artist(entry.data)),
          ...(result.albumsV2?.items ?? []).map(entry => found.album(entry.data)),
          ...(result.playlists?.items ?? []).map(entry => found.playlist(entry.data))
        ].filter(item => item.Uri)
      };
    },
    devices: async () => {
      const { devices, activeDevice } = platform.ConnectAPI.getState();
      return {
        Items: [activeDevice, ...devices.filter(device => device.id !== activeDevice?.id)]
          .filter(Boolean)
          .map(device => ({ ...listed("device", device.id, device.name, device.type, ""), Active: device.id === activeDevice?.id }))
      };
    },
    transfer: async ({ Uri }) => {
      await platform.ConnectAPI.transferPlayback(Uri);
      await until(() => platform.ConnectAPI.getState().activeDevice?.id === Uri, "Spotify kept the old device");
      return said(`Playing on ${platform.ConnectAPI.getState().activeDevice.name}`);
    },
    play: ({ Uri, Context, Uid }) => (Context ? playing({ uri: Context }, { skipTo: { uri: Uri, uid: Uid || undefined } }, state => state.item?.uri === Uri) : Uri.startsWith("spotify:track:") ? playing({ uri: Uri }, {}, state => state.item?.uri === Uri) : playUri(Uri)),
    skip: async ({ Uri, Uid }) => {
      await player.skipTo({ uri: Uri, uid: Uid });
      await until(() => player.getState().item?.uri === Uri, "Spotify did not skip to it");
      return said(`Playing ${player.getState().item.name}`);
    },
    add: async ({ Uri }) => {
      const count = async () => (await queued()).filter(track => track.uri === Uri).length;
      const before = await count();
      await player.addToQueue([{ uri: Uri }]);
      await until(async () => (await count()) > before, "Spotify did not add it");
      return said("Added to the queue");
    },
    remove: async ({ Uri, Uid }) => {
      await player.removeFromQueue([{ uri: Uri, uid: Uid }]);
      await until(async () => !(await queued()).some(track => track.uid === Uid), "Spotify kept it in the queue");
      return said("Removed from the queue");
    },
    radio: async ({ Uri }) => {
      const body = await Spicetify.CosmosAsync.get(`https://spclient.wg.spotify.com/inspiredby-mix/v2/seed_to_playlist/${Uri}?response-format=json`);
      if (!body?.mediaItems?.length) throw new Error("Spotify has no radio for this");
      await playUri(body.mediaItems[0].uri);
      return said("Radio started");
    },
    saved: async ({ Uri, Text = "", Offset = 0 }) => {
      const { items, totalLength } = await playlistsAround(Uri, { textFilter: Text, offset: Offset });
      const songs = count => (count ? `${count} ${count === 1 ? "song" : "songs"}` : "");
      return paged(items.map(entry => ({ ...listed("playlist", entry.uri, entry.name, songs(entry.trackCount), picture(entry.images)), Active: entry.hasCuratedItems })), Offset, totalLength);
    },
    save: async ({ Uri, Context, On }) => {
      await platform.CurationAPI.curateItems(Uri, On ? [Context] : [], On ? [] : [Context]);
      await until(async () => (await holding(Uri)).some(entry => entry.uri === Context) === On, On ? "Spotify did not add it" : "Spotify did not remove it");
      const name = isLiked(Context) ? "Liked songs" : (await platform.PlaylistAPI.getMetadata(Context)).name;
      await findSaved();
      return said(On ? `Added to ${name}` : `Removed from ${name}`);
    },
    create: async ({ Text, Uri }) => {
      const created = await platform.RootlistAPI.createPlaylist(Text, { before: "start" });
      if (!created) throw new Error("Spotify did not create the playlist");
      return requests.save({ Uri, Context: created, On: true });
    },
    volume: async ({ Value }) => {
      Spicetify.Player.setVolume(Value / 100);
      return {};
    },
    like: async ({ On }) => {
      if (Spicetify.Player.getHeart() !== On) Spicetify.Player.toggleHeart();
      await until(() => Spicetify.Player.getHeart() === On, "Spotify did not save it");
      setTimeout(syncRemote, 100);
      return said(On ? "Added to Liked songs" : "Removed from Liked songs");
    }
  };

  const answer = async ({ Id, Name, ...wanted }) => {
    let reply;
    try {
      reply = await requests[Name](wanted);
    } catch (error) {
      console.warn(`Stagehand: ${Name} failed`, error);
      reply = { Error: error.message };
    }
    fetch(`${agent}/spotify-result`, { method: "POST", mode: "no-cors", body: JSON.stringify({ Id, ...reply }) });
  };

  const listen = async () => {
    for (;;) {
      try {
        (await (await fetch(`${agent}/spotify-requests`)).json()).forEach(answer);
        await sample();
        syncRemote();
      } catch {
        await wait(5000);
      }
    }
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
  Spicetify.Player.addEventListener("songchange", findSaved);
  platform.PlaylistAPI.getEvents().addListener("operation_complete", () => setTimeout(findSaved, 1000));
  setInterval(syncRemote, 1000);
  load();
  findSaved();
  follow();
  listen();
})();
