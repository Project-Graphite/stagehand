# Lyrics

Lyrics are the time-synced lines Stagehand shows on the case screen for the track Windows is playing.

## Track detection

Stagehand reads the current track from the Windows media session (`GlobalSystemMediaTransportControlsSessionManager`), which covers any player Windows can see. It prefers the session that is playing and keeps a smoothed playback clock between position updates. Title, artist, album, track number, duration, cover art and source application come from the session.

A session is treated as a video (`IsVideo`) when Windows reports a video playback type, when the source is a browser with no album and no artwork, or when the artwork is at least 1.25 times wider than tall. While lyrics are loading or not found for a video, the lyrics widget shows a now-watching card. For videos the LRCLIB match tolerates a larger duration gap.

## Sources

| Source | Used when | Notes |
| :--- | :--- | :--- |
| Lyrics cache | A `.lrc` file exists for the track | Looked up first, in `%LOCALAPPDATA%\Stagehand\lyrics-cache` |
| LRCLIB | No cache entry | `https://lrclib.net/api/get`, then `/api/search` with cleaned-up title and artist variants |
| Spotify through Spicetify | The extension `spicetify/stagehand.js` is installed and the track source is Spotify | The extension posts Spotify's own synced lines to the agent |

LRCLIB lookups time out after 12 seconds. The search variants strip `- Topic` from the artist, bracketed terms such as `official`, `video`, `lyric` or `remaster` from the title, `feat.` suffixes, and use the first listed artist. When several synced versions are found, the one whose line timings agree best with the others is chosen. Results are written to the cache. Instrumental tracks are recorded as `[instrumental]`.

Lines are parsed from LRC, including per-word timing.

## Timing

| Control | Location | Effect |
| :--- | :--- | :--- |
| `LyricOffsetSeconds` | **Settings**, **Lyrics screen**, **Lyrics timing** | Global offset, -1 to 1.5 s in steps of 0.05, default 0.1 |
| Per-song nudge | **Home**, now-playing card, `Lyrics timing for this song` | Steps of 0.1 s, stored per track in `nudges.json` |

## Appearance

The **Screen** page, **Lyrics** section sets size, alignment, font, highlight (`Lines` or `Words`), colours, glow, line spacing, number of visible lines and animation. See [Configuration](../configuration.md) for the setting names.

`RomanizeMode` shows romanised text for Japanese and Korean lyrics: `Off`, `Below` (under each line) or `Only`. Japanese readings use the dictionary in `assets/kanji-readings.gz`, derived from JMdict.

## Limits

- Only synced lyrics are timed; a track with plain lyrics or none has nothing to follow.
- The Spicetify extension handles only `spotify:track:` items with synced lyrics; unsynced lyrics are ignored.
- The agent's listener on port 47820 accepts the extension's posts only from the Spotify web origin. See [Local HTTP interface](../reference/local-http.md).
