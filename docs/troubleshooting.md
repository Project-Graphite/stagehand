# Troubleshooting

Each row ties a symptom to a cause in the code. **Settings**, **Diagnostics** shows the state of L-Connect 3, OpenRGB, the keyboard, the microphone and the agent, and lists recent errors; the full log is `%LOCALAPPDATA%\Stagehand\log.txt`.

| Symptom | Cause | Resolution |
| :--- | :--- | :--- |
| The header shows `No lyrics screen` and nothing appears on the case screen | No non-primary display was found; the case screen is not a Windows display | Switch on **Secondary screen** in L-Connect 3. Choose the display under **Settings**, **General**, **Lyrics screen** if the automatic choice (aspect ratio above 3.5) is wrong |
| The **Lights** page shows `L-Connect 3 isn't running`, and the case switches on **Home** are missing | L-Connect 3 x OpenRGB is not running, so `127.0.0.1:11021` does not answer | Start L-Connect 3. Stagehand reconnects and reapplies the lighting when it returns |
| Screens switch back on or stay on after being switched off | The agent re-applies the off state every 30 seconds; it only does so while it runs | Confirm the agent is running in **Diagnostics** |
| No lyrics appear for a track | LRCLIB has no synced lyrics for it, or the lookup timed out (12 seconds) | Try another player or use the Spicetify extension for Spotify. A cached `.lrc` in `lyrics-cache` takes precedence over a new lookup; delete it to fetch again |
| Lyrics run early or late | The synced timing differs from the recording | Adjust `Lyrics timing` under **Settings**, or the per-song timing on **Home** |
| Spotify lyrics from Spicetify do not arrive | The agent could not bind port 47820, or the extension is not loaded | Check `log.txt` for `spotify lyrics:` entries and free the port; re-apply the extension |
| `Keyboard` tab is missing, or **Diagnostics** shows `Not found` | The keyboard is not connected by cable, or is not the supported model | Connect it by cable. Other models are not recognised |
| `Microphone not found` | No supported Fifine microphone is attached | Attach a supported model; **Diagnostics** shows `Not found` for it |
| GPU tiles are missing, or the heat alert never fires | No NVIDIA card; readings come from NVML | No resolution; the GPU tiles and `gpuHot` trigger need an NVIDIA card |
| Weather shows nothing | No city is chosen, or Open-Meteo is unreachable | Choose a city on the **Screen** page's weather setup and check the network |
| Wallpaper Engine background does not show | Wallpaper Engine is not running or its project was not found | Start Wallpaper Engine and pick the wallpaper again |
| Update check says offline | `api.github.com` was unreachable (10 second timeout) | Retry with `Check for updates` under **About** |
| Settings unreadable after a crash | A data file was truncated | Stagehand loads the `.bak` copy automatically and logs `<file> is unreadable, using its backup`. Restore a backup archive if both are lost |
| A restored backup is refused | `That file isn't a Stagehand backup`, or an entry exceeds 32 MiB, or a rule uses an unknown trigger or action | Use a `.zip` made by **Back up everything**, from a compatible version |
