# Lyrics

Lyrics are shown on the case screen for tracks playing in Spotify. Everything else Windows plays shows a [media card](case-screen.md#media-card) with its picture and title.

## Track detection

Stagehand reads the current track from the Windows media session (`GlobalSystemMediaTransportControlsSessionManager`), which covers any player Windows can see. It prefers the session that is playing. Title, artist, album, track number, duration, cover art and source application come from the session.

A session is treated as a video (`IsVideo`) when Windows reports a video playback type, when the source is a browser with no album and no artwork, or when the artwork is at least 1.25 times wider than tall. The media card is labelled `NOW WATCHING` for a video and `NOW PLAYING` otherwise.

## Sources

Lyrics reach the agent only through the Spicetify extension `spicetify/stagehand.js`, which runs inside Spotify. Stagehand itself makes no lyrics request.

| Source | Used when | Timing |
| :--- | :--- | :--- |
| Spicy Lyrics | [Spicy Lyrics](https://github.com/Spikerko/spicy-lyrics) is installed in Spotify and has loaded lyrics for the track | Per syllable, per line or none, as Spicy Lyrics has them, with background vocals and the second singer's side |
| Spotify | Spicy Lyrics is not installed, or has nothing for the track after about 3 seconds | Per line, or none |

The extension reads the lyrics Spicy Lyrics keeps in Spotify's cache storage (`SpicyLyrics_LyricsStore…`), so both show the same words and timing. It does not call the Spicy Lyrics service. While Spicy Lyrics is still fetching a track, the extension shows Spotify's lines first and replaces them when Spicy Lyrics' lyrics arrive, checking for up to 20 seconds.

## Keeping Spotify patched

A Spotify update replaces the patched client and unloads the extension. While `KeepSpotifyPatched` is on (**Settings**, **Advanced**, **Keep Spotify patched**, on by default), the agent checks once a minute, when Spotify is installed, and repairs what is missing.

| Missing | What the agent does |
| :--- | :--- |
| Spicetify (`%LOCALAPPDATA%\spicetify\spicetify.exe`) | Downloads the latest Windows x64 release of [Spicetify](https://github.com/spicetify/cli) from GitHub and extracts it there |
| Marketplace (`%APPDATA%\spicetify\CustomApps\marketplace`) | Downloads the latest [Marketplace](https://github.com/spicetify/marketplace) release, adds it to `custom_apps` and sets the `marketplace` theme when no theme is set |
| The Stagehand extension, or a different copy of it | Writes the copy built into Stagehand to `%APPDATA%\spicetify\Extensions\stagehand.js` and adds it to `extensions` |
| The patch, after a Spotify update (`Spotify\Apps\xpui.spa` is back) | Runs `spicetify -q backup apply`; if that fails, `spicetify -q upgrade`, which updates Spicetify and patches again |

**Settings**, **Advanced**, **Repair Spotify now** runs the same steps on demand, whether or not the switch is on: it installs what is missing, then patches Spotify again from a fresh backup (`spicetify -q restore backup apply`, or `backup apply` after an update) right away, even while music plays, falling back to `spicetify -q upgrade`. Only one run, automatic or manual, patches at a time.

Applying restarts Spotify, so the agent waits until Spotify is not playing. When Spotify is closed it patches without starting it (`-n`). After a failure it waits 30 minutes before trying again. Every step is logged with the prefix `spicetify:`, and **Diagnostics** shows the state as the `Spicetify` check.

Spicy Lyrics itself is installed once from the Marketplace. Spotify keeps it across updates, so it needs no repair.

| Lyrics type | Shown as |
| :--- | :--- |
| `Syllable` | Each syllable lights up on its own start and end time |
| `Line` | The highlight sweeps across the line over the line's duration, or the whole line lights up when `Highlight` is `Lines` |
| `Static` | Unsynced lines, paced evenly across the track |

A silence of 3 seconds or more between lines, or before the first line, shows three dots.

## Motion

The lyrics move the way Spicy Lyrics moves them in Spotify.

| Element | Behaviour |
| :--- | :--- |
| Word | Rests at 95% size, swells to 104% while it is sung and settles at full size on a spring, with a soft glow while sung |
| Held note | A syllable held for a second or more lights up letter by letter, each letter swelling to 117.5% |
| Line | The current line is sharp and full size. Other lines sit at 95%, dimmed, and blur more the further they are from the current line |
| Interlude | The three dots appear only while the interlude plays, light up one after another, then swell and vanish before the next line |

Letter-by-letter notes apply to left-to-right text with per-syllable timing.

Podcast episodes, local files without lyrics, tracks with no lyrics and Spotify without the extension show the media card. Without the extension the card appears after 8 seconds.

## Timing

For Spotify the playback clock follows Spotify's own position, which the extension samples four times a second and sends once a second and on every seek, pause or track change. For other players the clock follows the Windows media session.

| Control | Location | Effect |
| :--- | :--- | :--- |
| `LyricOffsetSeconds` | **Settings**, **Lyrics screen**, **Lyrics timing** | Global offset, -1 to 1.5 s in steps of 0.05, default 0.1 |
| Per-song nudge | **Home**, now-playing card, `Lyrics timing for this song`, shown while synced lyrics play | Steps of 0.1 s, stored per track in `nudges.json` |

## Appearance

The **Screen** page, **Lyrics** section sets size, alignment, font, highlight (`Lines` or `Words`), colours, glow, line spacing, number of visible lines and animation. See [Configuration](../configuration.md) for the setting names.

`RomanizeMode` shows romanised text for Japanese and Korean lyrics: `Off`, `Below` (under each line) or `Only`. Japanese readings use the dictionary in `assets/kanji-readings.gz`, derived from JMdict.

## Limits

- Lyrics need Spotify with Spicetify and the Stagehand extension, which the agent installs and keeps patched. Word-by-word timing also needs Spicy Lyrics, installed from the Marketplace.
- The extension depends on how Spicy Lyrics stores its cache; if a Spicy Lyrics update changes it, Spotify's own lines are used.
- The agent's listener on port 47820 accepts the extension's posts only from the Spotify web origin. See [Local HTTP interface](../reference/local-http.md).
