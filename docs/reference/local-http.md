# Local HTTP interface

The agent listens on `http://localhost:47820/` for the Spicetify extension and the settings app.

The listener is local only and has no authentication. Requests are accepted by origin: requests from `https://xpui.app.spotify.com` (the Spotify web client) are accepted on the Spotify endpoints, and requests without an `Origin` header (the settings app) on the others. Anything else returns `404`. Request bodies larger than 4 MiB return `400`. If the port cannot be bound, the agent logs the failure and runs without the listener.

## Endpoints

| Method | Path | Caller | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/spotify-lyrics` | Spicetify extension | Sends the lyrics of the current Spotify item: `Title`, `Artist`, `Source` (`Spicy Lyrics` or `Spotify`) and `Lyrics`, an object in Spicy Lyrics' format (`Type` is `Syllable`, `Line` or `Static`), or `null` when there are none. Returns `204` |
| `POST` | `/spotify-state` | Spicetify extension | Sends Spotify's playback state: `Title`, `Artist`, `Playing`, `Position` (milliseconds) and `At` (the Unix time in milliseconds the position was true), `Liked`, `Queue` (with each track's `Uri` and `Uid`), `Uri`, `Volume`, `SavedIn` (the names of the user's own playlists the song is in) and `Api` (`2` when the extension takes requests, `3` when it also takes `saved`, `save` and `create`). Returns `{"commands": [...], "lyrics": true}`: the pending command, if any, and whether the agent already holds lyrics for that title and artist. The extension sends its lyrics again when `lyrics` is `false` |
| `GET` | `/spotify-remote` | Settings app | Returns the latest Spotify state as JSON, or `null` when it is stale |
| `POST` | `/spotify-command` | Settings app | Queues a command for the extension; the body is `like` or `unlike`. Returns `204`; any other command returns `400` |
| `POST` | `/spotify-request` | Another app on this PC, such as Slate | Asks Spotify for something and holds the answer until the extension replies, up to 12 seconds. The body is `{"Name": ...}` with its arguments: `queue`, `playlists`, `albums`, `artists`, `liked`, `recent`, `open` (`Uri`, `Offset`), `search` (`Text`), `devices`, `transfer` (`Uri` of the device), `play` (`Uri`, optional `Context` and `Uid`), `skip` and `remove` (`Uri`, `Uid`), `add` and `radio` (`Uri`), `saved` (`Uri`, optional `Text` and `Offset`: the playlists the user can change, with `Active` on those holding the song), `save` (`Uri`, the playlist as `Context`, `On`), `create` (a playlist named `Text` holding `Uri`), `volume` (`Value` from 0 to 100) and `like` (`On`). Replies with a list (`Items`), a sentence (`Say`) or an `Error` |
| `GET` | `/spotify-requests` | Spicetify extension | Waits up to 4 seconds for requests, which also keeps the state fresh while Spotify is minimised and its timers are slowed down, and returns them, each with an `Id` |
| `POST` | `/spotify-result` | Spicetify extension | Answers one request by its `Id`. Returns `204` |
| `GET` | `/shortcuts` | Another app on this PC, such as Slate | Returns `Lights` and `Screens` (`true` while on) and `EverythingOff` |
| `POST` | `/shortcut` | Another app on this PC, such as Slate | Does what the shortcut does; the body is `lights`, `screens` or `everything`. `everything` a second time turns everything back on. Replies with a sentence (`Say`) or an `Error`; any other name returns `400` |
| `POST` | `/viewing` | Another app on this PC, such as Duet | Says that someone is viewing this PC from another device for the next 0 to 60 seconds; the body is that number. Send it again before the time is over, and `0` at the end. Meanwhile **Everything off** leaves the monitors on when they wake and does not count input from other apps as someone at the PC. Returns the same as `/shortcuts`; any other body returns `400` |
| `POST` | `/preview` | Settings app | Applies a live preview to the hardware before a change is saved. Returns `204` |

Lyrics sent to `/spotify-lyrics` and the position sent to `/spotify-state` are used only when the playing track's source is Spotify and its title and artist match. The position is ignored once the state is older than 6 seconds.
