# Using Stagehand

The settings app has six pages: Home, Screen, Lights, Case screens, Automations and Settings. Changes apply immediately; the agent reloads the settings file as it changes.

## The agent

The agent lives in the tray. It runs the case screen, the lights and the automations whether or not the settings window is open. Double-click the tray icon to open the settings, or choose **Quit** to stop it. If the agent exits with an error it is started again by the settings app.

## Screen

The Screen page chooses what the case screen shows.

- **Background**: album cover, an image or video, Wallpaper Engine, or a plain dark gradient. Every scene uses it unless a scene has its own.
- **Scenes**: pick one for each situation (music playing, nothing playing, gaming) and edit any scene. Widgets are lyrics, cover, song details, a bottom song line, clock, PC stats and weather. A scene can use a preset layout or place widgets freely on the canvas.
- **Lyrics**: size, alignment, font, highlight (lines or words), colours, glow, line spacing, number of visible lines and romanisation for Japanese and Korean. A timing offset corrects lyrics that run early or late.

When a video or film is playing, a now-watching card is shown instead, unless the video is a music video that has lyrics.

## Lights

Two switches sit at the top of the Lights page:

- **RGB lighting** switches off the lights reachable through L-Connect 3 and OpenRGB.
- **Screens** switches off the cooler screen, the fan screens and the case screen.

Both restore the earlier state when switched back on. Open **What the switches control** to untick anything they should leave alone. The Settings page can assign a hotkey to each switch.

Below the switches:

- **Profiles** remember the effect, colours, speed, brightness and direction of every light.
- **Themes** set a look for the whole rig.
- **Music sync** makes lights, and optionally fans and cooler, follow the beat.
- **Calibrated white** corrects each device so white matches across the case.

## Case screens

Content and looks for the fan and cooler screens, including the cooler's own background and black screensaver.

## Automations

A rule has triggers, a match mode (all or any) and actions.

| Triggers | Actions |
| :--- | :--- |
| Time window, game running, program running, program focused, music playing, music stopped, idle minutes, GPU temperature, PC locked | Switch scene, apply a profile or theme, lights off, screens off, set a colour, pulse red, set the volume |

Night mode, Heat alert and Game mode exist as starting rules.

## Spotify through Spicetify

Stagehand normally gets lyrics from LRCLIB. If you use [Spicetify](https://spicetify.app), the extension `spicetify/stagehand.js` posts Spotify's own synced lines to `localhost:47820`, which the agent listens on.
