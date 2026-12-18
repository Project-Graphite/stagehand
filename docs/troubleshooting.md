# Troubleshooting

Each row ties a symptom to a cause in the code. **Settings**, **Diagnostics** shows the state of L-Connect 3, OpenRGB, the keyboard, the microphone and the agent, and lists recent errors; the full log is `%LOCALAPPDATA%\Stagehand\log.txt`.

| Symptom | Cause | Resolution |
| :--- | :--- | :--- |
| The header shows `No lyrics screen` and nothing appears on the case screen | No non-primary display was found; the case screen is not a Windows display | Switch on **Secondary screen** in L-Connect 3. Choose the display under **Settings**, **General**, **Lyrics screen** if the automatic choice (aspect ratio above 3.5) is wrong |
| The **Lighting** page shows `L-Connect 3 isn't running`, and the case switches on **Home** are missing | L-Connect 3 x OpenRGB is not running, so `127.0.0.1:11021` does not answer | Start L-Connect 3. Stagehand reconnects and reapplies the lighting when it returns |
| Screens switch back on or stay on after being switched off | The agent re-applies the off state every 30 seconds; it only does so while it runs | Confirm the agent is running in **Diagnostics** |
| A Spotify track shows the media card instead of lyrics | Neither Spicy Lyrics nor Spotify has lyrics for it, or the extension is not loaded | Open the track's lyrics in Spotify to check. If Spotify has them, see the row on lyrics not arriving |
| Lyrics light up line by line, not word by word | Spicy Lyrics is not installed, has only line timing for the track, or changed how it stores lyrics | Install Spicy Lyrics from the Spicetify Marketplace. **Home** shows the source and timing of the current lyrics |
| Lyrics run early or late | The synced timing differs from the recording, or the audio output adds delay | Adjust `Lyrics timing` under **Settings**, or the per-song timing on **Home** |
| Spotify lyrics from Spicetify do not arrive | The agent could not bind port 47820, or the extension is not loaded or is an older copy | Check `log.txt` for `spotify lyrics:` entries and free the port. The `Spicetify` check in **Diagnostics** shows whether Spotify is patched |
| Lyrics stop after a Spotify update | Spotify replaced the patched client; the agent patches it again once Spotify is not playing | Pause Spotify for a moment, or use **Settings**, **General**, **Repair Spotify now**. If the `Spicetify` check stays red, check `log.txt` for `spicetify:` entries; the agent retries 30 minutes after a failure |
| `Keyboard` tab is missing, or **Diagnostics** shows `Not found` | The keyboard is not connected by cable, or is not the supported model | Connect it by cable. Other models are not recognised |
| `Microphone not found` | No supported Fifine microphone is attached | Attach a supported model; **Diagnostics** shows `Not found` for it |
| GPU tiles are missing, or the heat alert never fires | No NVIDIA card; readings come from NVML | No resolution; the GPU tiles and `gpuHot` trigger need an NVIDIA card |
| Weather shows nothing | No city is chosen, or Open-Meteo is unreachable | Choose a city on the **Case screen** page's weather setup and check the network |
| FPS reads **needs permission** | You are not an administrator or in Performance Log Users | Choose **Allow FPS measuring** in the FPS module's options, then sign out of Windows and back in |
| FPS reads **nothing measured** | The app in front draws with Vulkan or OpenGL, or isn't drawing | Bring the game to the front; Vulkan and OpenGL games count only when they present through DirectX |
| Wallpaper Engine background does not show | Wallpaper Engine is not running or its project was not found | Start Wallpaper Engine and pick the wallpaper again |
| Update check says offline | `api.github.com` was unreachable (10 second timeout) | Retry with `Check for updates` under **About** |
| Settings unreadable after a crash | A data file was truncated | Stagehand loads the `.bak` copy automatically and logs `<file> is unreadable, using its backup`. Restore a backup archive if both are lost |
| A restored backup is refused | `That file isn't a Stagehand backup`, or an entry exceeds 32 MiB, or a rule uses an unknown trigger or action | Use a `.zip` made by **Back up everything**, from a compatible version |
