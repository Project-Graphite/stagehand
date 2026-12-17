export type Need = 'case' | 'keyboard' | 'hasMic' | 'micLights';

export const places = {
  home: { label: 'Home', hash: '#/home' },
  scenes: { label: 'Case screen · Scenes', hash: '#/screen?tab=scenes' },
  background: { label: 'Case screen · Background', hash: '#/screen?tab=background' },
  lyrics: { label: 'Case screen · Lyrics look', hash: '#/screen?tab=lyrics' },
  profiles: { label: 'Lighting · Profiles', hash: '#/lights?tab=profiles', needs: 'case' },
  themes: { label: 'Lighting · Themes', hash: '#/lights?tab=themes', needs: 'case' },
  music: { label: 'Lighting · Music sync', hash: '#/lights?tab=music', needs: 'case' },
  ambient: { label: 'Lighting · Ambient', hash: '#/lights?tab=ambient', needs: 'case' },
  white: { label: 'Lighting · White correction', hash: '#/lights?tab=white' },
  fans: { label: 'Fans and cooler · Fans', hash: '#/case-screens?tab=fans' },
  cooler: { label: 'Fans and cooler · Cooler', hash: '#/case-screens?tab=cooler' },
  keyboard: { label: 'Keyboard', hash: '#/keyboard', needs: 'keyboard' },
  microphone: { label: 'Microphone', hash: '#/microphone' },
  automations: { label: 'Automations', hash: '#/automations' },
  general: { label: 'Settings · General', hash: '#/settings?tab=general' },
  shortcuts: { label: 'Settings · Shortcuts', hash: '#/settings?tab=shortcuts', needs: 'case' },
  backup: { label: 'Settings · Backup', hash: '#/settings?tab=backup' },
  diagnostics: { label: 'Settings · Diagnostics', hash: '#/settings?tab=diagnostics' },
  about: { label: 'Settings · About', hash: '#/settings?tab=about' },
} satisfies Record<string, { label: string; hash: string; needs?: Need }>;

export interface SearchEntry {
  at: keyof typeof places;
  section: string;
  label: string;
  description?: string;
  keywords?: string;
  needs?: Need;
}

export const searchIndex: SearchEntry[] = [
  { at: 'home', section: 'Home', label: 'RGB lighting', description: 'Switch the case lights on or off.', keywords: 'quick lights toggle', needs: 'case' },
  { at: 'home', section: 'Home', label: 'Screens', description: 'Switch the fan, cooler and 9.2″ screens on or off.', keywords: 'quick toggle display', needs: 'case' },
  { at: 'home', section: 'Home', label: 'Music sync', description: 'Lights follow the music while it plays.', keywords: 'quick beat', needs: 'case' },
  { at: 'home', section: 'Home', label: 'Sleep timer', description: 'Fade the music out and pause it after a while.', keywords: 'quick night timer pause' },
  { at: 'home', section: 'Case screen scene', label: 'Case screen scene', description: 'Show one scene until you go back to automatic.', keywords: 'override pick switch' },
  { at: 'home', section: 'Favourites', label: 'Favourites', description: 'Right-click anything and choose Add to favourites.', keywords: 'pin shortcut star' },

  { at: 'scenes', section: 'Scenes', label: 'While music plays', description: 'The scene that shows lyrics and song details.', keywords: 'scene music lyrics' },
  { at: 'scenes', section: 'Scenes', label: 'When nothing plays', description: 'The scene after the music has stopped for a while.', keywords: 'scene idle clock' },
  { at: 'scenes', section: 'Scenes', label: 'While gaming', description: 'The scene while a game is running.', keywords: 'scene game' },
  { at: 'scenes', section: 'Scenes', label: 'Switch to the idle scene after', description: 'How long the music has to stay paused first.', keywords: 'idle delay pause' },
  { at: 'scenes', section: 'Scenes', label: 'Transition', description: 'How long scenes take to fade into each other.', keywords: 'fade crossfade seconds' },
  { at: 'scenes', section: 'All scenes', label: 'All scenes', description: 'Open, duplicate or delete a scene, or make a new one.', keywords: 'new scene layout widgets modules edit' },
  { at: 'background', section: 'Background', label: 'Background', description: 'Used by every scene, unless a scene has its own.', keywords: 'wallpaper cover blur brightness colour strength backdrop' },
  { at: 'lyrics', section: 'Lyrics look', label: 'Lyrics look', description: 'Size, alignment, highlight, romanized lyrics, font, colours and glow.', keywords: 'font size align highlight word romaji colour glow spacing context lines animation' },

  { at: 'profiles', section: 'Profiles', label: 'Profiles', description: 'The effect, colours, speed, brightness and direction of every light.', keywords: 'lighting profile effect new' },
  { at: 'profiles', section: 'Devices', label: 'Devices', description: 'Give a device its own effect, or switch it off to leave it alone.', keywords: 'ram gpu argb fans cooler reorder' },
  { at: 'profiles', section: 'Profiles', label: 'What the switches control', description: 'Untick anything the lights and screens switches should leave alone.', keywords: 'exclude power scope' },
  { at: 'themes', section: 'Themes', label: 'Themes', description: 'Lighting, the 9.2″ screen, the cooler, the fans, the keyboard and the mic in one go.', keywords: 'whole rig preset look' },
  { at: 'music', section: 'Music sync', label: 'Sync lights to music', description: 'Lights follow the music while it plays.', keywords: 'beat spectrum pulse wave meter' },
  { at: 'music', section: 'Colours', label: 'Colours', description: 'The music sync colour or a rainbow.', keywords: 'music colour rainbow' },
  { at: 'music', section: 'Fans and cooler', label: 'Fans and cooler', description: 'How the fans and cooler follow the music.', keywords: 'music fan intensity behaviour' },
  { at: 'music', section: 'Fine-tune', label: 'Fine-tune', description: 'Sensitivity, smoothing and brightness cap.', keywords: 'music sensitivity smoothing brightness' },
  { at: 'ambient', section: 'Ambient', label: 'Light the case from the screen', description: 'The case takes its colours from the edges of a monitor.', keywords: 'ambilight monitor edges saturation smoothing black bars' },
  { at: 'white', section: 'Case', label: 'Case', description: 'Each lighting device in the case, so white looks the same on all of them.', keywords: 'white balance calibrate warm cool fans strips correction', needs: 'case' },
  { at: 'white', section: 'Case', label: 'Show white', description: 'Lights it in plain white so you can compare it with the case while you adjust.', keywords: 'preview compare calibration', needs: 'case' },
  { at: 'white', section: 'Keyboard', label: 'Keyboard', description: "Red switches tint the keyboard's white warm. Make it cooler or lower the red to match the case.", keywords: 'white warm cool red green blue tint correction', needs: 'keyboard' },
  { at: 'white', section: 'Dim keyboard', label: 'Dim keyboard', description: "The keyboard's white shifts as it dims. Tune it again here at half brightness.", keywords: 'white warm cool red green blue tint correction dimmed low brightness', needs: 'keyboard' },
  { at: 'white', section: 'Mic', label: 'Mic', description: "For a ring whose factory white is off. Applies to whites Stagehand draws on the mic.", keywords: 'white warm cool red green blue tint correction ring', needs: 'micLights' },

  { at: 'fans', section: 'Fans', label: 'Brightness', description: 'Brightness of every fan screen.', keywords: 'fan lcd dim' },
  { at: 'fans', section: 'Fans', label: 'Rotation', description: 'Turns the picture on every screen.', keywords: 'fan rotate orientation' },
  { at: 'fans', section: 'Fans', label: 'Startup screen', description: 'What the fans show before L-Connect takes over.', keywords: 'fan boot' },
  { at: 'cooler', section: 'Cooler screen', label: 'Cooler screen', description: 'The HydroShift II OLED Curve: 2D template, 3D scene or layout.', keywords: 'cooler oled pump template' },
  { at: 'cooler', section: 'Screen saver', label: 'Screen saver', description: 'Rests the OLED pixels every few minutes.', keywords: 'cooler burn in oled black' },
  { at: 'cooler', section: 'Cooler screen', label: 'Clock when offline', description: "Shows the time while L-Connect isn't running.", keywords: 'cooler time' },

  { at: 'keyboard', section: 'Keyboard lighting', label: 'Lighting', description: 'Leave alone, own lighting or follow the case.', keywords: 'keyboard al80 backlight rgb mode effect colour hue saturation speed brightness' },
  { at: 'keyboard', section: 'Keymap', label: 'Keymap', description: 'Remap keys and the knob on every layer.', keywords: 'keys layer remap encoder knob via keycode' },
  { at: 'keyboard', section: 'Keymap', label: 'Key tester', description: "Lights up each key as you press it, read straight from the keyboard's switches.", keywords: 'test switches pressed' },
  { at: 'keyboard', section: 'Macros', label: 'Macros', description: 'A macro plays when you press the key it is assigned to in the keymap.', keywords: 'type text keystroke sequence record' },

  { at: 'microphone', section: 'Mic gain', label: 'Gain', description: 'Saved inside the mic, so it applies in every app.', keywords: 'microphone volume input level db loudness', needs: 'hasMic' },
  { at: 'microphone', section: 'Mic lighting', label: 'Lighting', description: "Mic's own, own colour or follow the case.", keywords: 'mic ring led effect rgb mode colour brightness glitch music', needs: 'micLights' },
  { at: 'microphone', section: 'Fixed level', label: 'Level', description: 'Puts the Windows microphone level back when call apps move it.', keywords: 'mic zoom teams browser volume hold lock input' },
  { at: 'microphone', section: 'Silenced apps', label: 'Add an app', description: 'Keeps an app at 0 volume on the outputs you tick.', keywords: 'mute discord volume stream mix silence' },

  { at: 'automations', section: 'Automations', label: 'Automations', description: 'Rules change the case screen, lights and screens while their conditions hold.', keywords: 'rule trigger game schedule night time process add' },

  { at: 'general', section: 'Startup', label: 'Start with Windows', description: 'Open Stagehand when you sign in.', keywords: 'autostart boot login launch run' },
  { at: 'general', section: 'Startup', label: 'Tray icon', description: 'Without it, open Stagehand from the Start menu.', keywords: 'notification area system tray hide' },
  { at: 'general', section: 'Lyrics screen', label: 'Screen', description: 'Ultra-wide screens are found automatically.', keywords: 'display monitor second lyrics choose' },
  { at: 'general', section: 'Lyrics screen', label: 'Keep windows off the lyrics screen', description: "Other programs' windows are moved to your main screen when they land on the lyrics screen.", keywords: 'move windows apps display' },
  { at: 'general', section: 'Lyrics screen', label: 'Keep the mouse off the lyrics screen', description: 'Turn it off to hover the lyrics screen for playback controls and click a lyric to jump to it.', keywords: 'cursor pointer click hover' },
  { at: 'general', section: 'Lyrics screen', label: 'Playback controls on hover', description: 'Previous, play and next appear when the pointer is over the screen.', keywords: 'buttons media next previous pause' },
  { at: 'general', section: 'Lyrics screen', label: 'Lyrics timing', description: 'Raise it if lines light up late, lower it if they run early.', keywords: 'offset sync delay seconds early late' },
  { at: 'general', section: 'Lyrics screen', label: 'Keep Spotify patched', description: "Installs Spicetify, Marketplace and the Stagehand extension when they're missing, and patches Spotify again after it updates.", keywords: 'spicetify spotify update extension marketplace spicy lyrics reinstall backup apply' },
  { at: 'general', section: 'Lyrics screen', label: 'Repair Spotify now', description: 'Reinstalls what is missing and patches Spotify again from a fresh backup right away, even while music plays.', keywords: 'spicetify spotify fix broken lyrics manual reinstall backup apply restore' },
  { at: 'general', section: 'Sleep timer', label: 'Fade out', description: 'How long the music takes to fade out before it pauses.', keywords: 'sleep timer volume seconds music' },
  { at: 'general', section: 'Sleep timer', label: 'Then turn off the case lights', description: 'When the sleep timer ends.', keywords: 'sleep timer lights off', needs: 'case' },
  { at: 'general', section: 'Sleep timer', label: 'Then turn off the case screens', description: 'When the sleep timer ends.', keywords: 'sleep timer screens off', needs: 'case' },
  { at: 'general', section: 'General', label: 'Stop Stagehand', description: 'Closes the lyrics screen and the background agent until you open Stagehand again.', keywords: 'quit exit close agent power' },

  { at: 'shortcuts', section: 'Shortcuts', label: 'RGB lighting on or off', description: 'Hotkey that switches the case lights.', keywords: 'hotkey keyboard shortcut lights toggle' },
  { at: 'shortcuts', section: 'Shortcuts', label: 'Screens on or off', description: 'Hotkey that switches the case screens.', keywords: 'hotkey keyboard shortcut display toggle' },
  { at: 'shortcuts', section: 'Shortcuts', label: 'Everything off', description: 'Hotkey that turns off the lights, screens and monitors until you move the mouse or press a key.', keywords: 'hotkey keyboard shortcut monitors displays sleep night blank' },

  { at: 'backup', section: 'Backup and restore', label: 'Back up everything', description: 'Settings, scenes, lighting profiles and themes, automation rules and saved keymaps in one .zip file.', keywords: 'export save zip' },
  { at: 'backup', section: 'Backup and restore', label: 'Restore from a backup', description: 'Shows what would change before anything is written.', keywords: 'import load zip' },

  { at: 'diagnostics', section: 'Diagnostics', label: 'Diagnostics', description: 'Checks for the agent, devices and the case software.', keywords: 'health status errors log problems troubleshoot' },
  { at: 'diagnostics', section: 'Diagnostics', label: 'Background agent', description: 'Lights, lyrics and automations are paused until it starts.', keywords: 'running uptime restart' },
  { at: 'diagnostics', section: 'Diagnostics', label: 'Recent errors', keywords: 'failures problems' },
  { at: 'diagnostics', section: 'Diagnostics', label: 'Log', keywords: 'file output debug' },

  { at: 'about', section: 'About', label: 'Updates', description: 'Check for a newer version of Stagehand.', keywords: 'upgrade version release download' },
  { at: 'about', section: 'About', label: 'Now playing', description: 'Windows media controls report the song, cover and position from any player.', keywords: 'spotify browser media how it works' },
  { at: 'about', section: 'About', label: 'Lyrics', description: 'Lyrics show for Spotify only, from Spicy Lyrics or Spotify through the Spicetify extension.', keywords: 'spicy spicetify spotify word how it works' },
  { at: 'about', section: 'About', label: 'PC stats', description: 'CPU and RAM readings come from Windows, GPU readings from the NVIDIA driver.', keywords: 'cpu gpu ram nvidia how it works' },
  { at: 'about', section: 'About', label: 'Case', description: 'Lights and screens switch through L-Connect 3 on this PC, so it must be running.', keywords: 'lian li l-connect how it works' },
  { at: 'about', section: 'About', label: 'Privacy', description: 'Stagehand sends nothing about what you play. Lyrics reach it from Spotify on this PC.', keywords: 'data network lookup how it works' },
];

const tokensOf = (text: string) => text.toLowerCase().split(/\s+/).filter(Boolean);

export function search(query: string, has: (need: Need) => boolean) {
  const words = tokensOf(query);
  if (words.length === 0) return [];
  return searchIndex
    .filter((entry) => {
      const place = places[entry.at];
      return (!('needs' in place) || has(place.needs)) && (!entry.needs || has(entry.needs));
    })
    .map((entry) => {
      const label = entry.label.toLowerCase();
      const secondary = `${entry.section} ${places[entry.at].label} ${entry.keywords ?? ''}`.toLowerCase();
      const description = (entry.description ?? '').toLowerCase();
      let score = 0;
      for (const word of words) {
        const found = label.startsWith(word) ? 6 : label.includes(word) ? 4 : secondary.includes(word) ? 2 : description.includes(word) ? 1 : 0;
        if (found === 0) return { entry, score: 0 };
        score += found;
      }
      return { entry, score };
    })
    .filter((result) => result.score > 0)
    .sort((first, second) => second.score - first.score)
    .slice(0, 8)
    .map((result) => result.entry);
}
