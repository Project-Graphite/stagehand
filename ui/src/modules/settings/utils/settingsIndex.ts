export type SettingsTab = 'general' | 'shortcuts' | 'microphone' | 'keyboard' | 'white' | 'advanced' | 'diagnostics' | 'about';

export interface SettingsEntry {
  tab: SettingsTab;
  section: string;
  label: string;
  description?: string;
  keywords?: string;
  needs?: 'hasMic' | 'micLights';
}

export const settingsIndex: SettingsEntry[] = [
  { tab: 'general', section: 'Startup', label: 'Start with Windows', description: 'Open Stagehand when you sign in.', keywords: 'autostart boot login launch run' },
  { tab: 'general', section: 'Startup', label: 'Tray icon', description: 'Without it, open Stagehand from the Start menu.', keywords: 'notification area system tray hide' },
  { tab: 'general', section: 'Lyrics screen', label: 'Keep the mouse off the lyrics screen', description: 'Turn it off to hover the lyrics screen for playback controls and click a lyric to jump to it.', keywords: 'cursor pointer click hover' },
  { tab: 'general', section: 'Lyrics screen', label: 'Playback controls on hover', description: 'Previous, play and next appear when the pointer is over the screen.', keywords: 'buttons media next previous pause' },
  { tab: 'general', section: 'General', label: 'Stop Stagehand', description: 'Closes the lyrics screen and the background agent until you open Stagehand again.', keywords: 'quit exit close agent power' },

  { tab: 'shortcuts', section: 'Shortcuts', label: 'RGB lighting on or off', description: 'Hotkey that switches the case lights.', keywords: 'hotkey keyboard shortcut lights toggle' },
  { tab: 'shortcuts', section: 'Shortcuts', label: 'Screens on or off', description: 'Hotkey that switches the case screens.', keywords: 'hotkey keyboard shortcut display toggle' },
  { tab: 'shortcuts', section: 'Shortcuts', label: 'Everything off', description: 'Hotkey that turns off the lights, screens and monitors until you move the mouse or press a key.', keywords: 'hotkey keyboard shortcut monitors displays sleep night blank' },

  { tab: 'microphone', section: 'Microphone', label: 'Gain', description: 'Saved inside the mic, so it applies in every app.', keywords: 'microphone volume input level db loudness', needs: 'hasMic' },
  { tab: 'microphone', section: 'Mic lighting', label: 'Lighting', description: "Mic's own, own colour or follow the case.", keywords: 'mic ring led effect rgb mode', needs: 'micLights' },
  { tab: 'microphone', section: 'Mic lighting', label: 'Colour', keywords: 'mic ring led swatch picker', needs: 'micLights' },
  { tab: 'microphone', section: 'Mic lighting', label: 'Follow the glitch effect', description: 'Flashes, strobes and tears land on the mic with the case.', keywords: 'mic glitch flash strobe', needs: 'micLights' },
  { tab: 'microphone', section: 'Mic lighting', label: 'Follow music sync', description: 'Pulses to the beat in the music sync colour.', keywords: 'mic beat pulse music', needs: 'micLights' },
  { tab: 'microphone', section: 'Mic lighting', label: 'Turn off with the case lights', description: 'Goes dark with the lights shortcut and the sleep timer.', keywords: 'mic dark off sleep', needs: 'micLights' },
  { tab: 'microphone', section: 'Mic lighting', label: 'Brightness', keywords: 'mic dim ring led', needs: 'micLights' },
  { tab: 'microphone', section: 'Fixed level', label: 'Level', description: 'Puts the Windows microphone level back when call apps move it.', keywords: 'zoom teams browser volume hold lock input' },
  { tab: 'microphone', section: 'Silenced apps', label: 'Add an app', description: 'Keeps an app at 0 volume on the outputs you tick.', keywords: 'mute discord volume stream mix silence' },

  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Lighting', description: 'Leave alone, own lighting or follow the case.', keywords: 'keyboard al80 backlight rgb mode' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Effect', keywords: 'keyboard animation breathing rainbow reactive' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Colour', description: 'For the effects that take a colour.', keywords: 'keyboard swatch picker' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Hue', keywords: 'keyboard colour wheel' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Saturation', keywords: 'keyboard colour vivid pale' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Speed', keywords: 'keyboard effect animation faster slower' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Follow the glitch effect', description: 'Flashes and strobes land on the keyboard with the case.', keywords: 'keyboard glitch flash strobe' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Follow music sync', description: 'Pulses to the beat in the music sync colour.', keywords: 'keyboard beat pulse music' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Turn off with the case lights', description: 'Goes dark with the lights shortcut and the sleep timer.', keywords: 'keyboard dark off sleep' },
  { tab: 'keyboard', section: 'Keyboard lighting', label: 'Brightness', keywords: 'keyboard dim backlight' },
  { tab: 'keyboard', section: 'Keymap', label: 'Keymap', description: 'Remap keys and the knob on every layer.', keywords: 'keys layer remap encoder knob via keycode' },
  { tab: 'keyboard', section: 'Keymap', label: 'Key tester', description: "Lights up each key as you press it, read straight from the keyboard's switches.", keywords: 'test switches pressed' },
  { tab: 'keyboard', section: 'Macros', label: 'Macros', description: 'A macro plays when you press the key it is assigned to in the keymap.', keywords: 'type text keystroke sequence record' },

  { tab: 'white', section: 'Case', label: 'Case', description: 'Each lighting device in the case, so white looks the same on all of them.', keywords: 'white balance calibrate warm cool fans strips correction' },
  { tab: 'white', section: 'Case', label: 'Show white', description: 'Lights it in plain white so you can compare it with the case while you adjust.', keywords: 'preview compare calibration' },
  { tab: 'white', section: 'Keyboard', label: 'Keyboard', description: "Red switches tint the keyboard's white warm. Make it cooler or lower the red to match the case.", keywords: 'white warm cool red green blue tint correction' },
  { tab: 'white', section: 'Dim keyboard', label: 'Dim keyboard', description: "The keyboard's white shifts as it dims. Tune it again here at half brightness.", keywords: 'white warm cool red green blue tint correction dimmed low brightness' },
  { tab: 'white', section: 'Mic', label: 'Mic', description: "For a ring whose factory white is off. Applies to whites Stagehand draws on the mic.", keywords: 'white warm cool red green blue tint correction ring', needs: 'micLights' },

  { tab: 'advanced', section: 'Lyrics screen', label: 'Screen', description: 'Ultra-wide screens are found automatically.', keywords: 'display monitor second lyrics choose' },
  { tab: 'advanced', section: 'Lyrics screen', label: 'Keep windows off the lyrics screen', description: "Other programs' windows are moved to your main screen when they land on the lyrics screen.", keywords: 'move windows apps display' },
  { tab: 'advanced', section: 'Lyrics screen', label: 'Lyrics timing', description: 'Raise it if lines light up late, lower it if they run early.', keywords: 'offset sync delay seconds early late' },
  { tab: 'advanced', section: 'Lyrics screen', label: 'Keep Spotify patched', description: "Installs Spicetify, Marketplace and the Stagehand extension when they're missing, and patches Spotify again after it updates.", keywords: 'spicetify spotify update extension marketplace spicy lyrics reinstall backup apply' },
  { tab: 'advanced', section: 'Lyrics screen', label: 'Repair Spotify now', description: 'Reinstalls what is missing and patches Spotify again from a fresh backup right away, even while music plays.', keywords: 'spicetify spotify fix broken lyrics manual reinstall backup apply restore' },
  { tab: 'advanced', section: 'Sleep timer', label: 'Fade out', description: 'How long the music takes to fade out before it pauses.', keywords: 'sleep timer volume seconds music' },

  { tab: 'diagnostics', section: 'Diagnostics', label: 'Diagnostics', description: 'Checks for the agent, devices and the case software.', keywords: 'health status errors log problems troubleshoot' },
  { tab: 'diagnostics', section: 'Diagnostics', label: 'Background agent', description: 'Lights, lyrics and automations are paused until it starts.', keywords: 'running uptime restart' },
  { tab: 'diagnostics', section: 'Diagnostics', label: 'Recent errors', keywords: 'failures problems' },
  { tab: 'diagnostics', section: 'Diagnostics', label: 'Log', keywords: 'file output debug' },

  { tab: 'about', section: 'About', label: 'Updates', description: 'Check for a newer version of Stagehand.', keywords: 'upgrade version release download' },
  { tab: 'about', section: 'About', label: 'Now playing', description: 'Windows media controls report the song, cover and position from any player.', keywords: 'spotify browser media how it works' },
  { tab: 'about', section: 'About', label: 'Lyrics', description: 'Lyrics show for Spotify only, from Spicy Lyrics or Spotify through the Spicetify extension.', keywords: 'spicy spicetify spotify word how it works' },
  { tab: 'about', section: 'About', label: 'PC stats', description: 'CPU and RAM readings come from Windows, GPU readings from the NVIDIA driver.', keywords: 'cpu gpu ram nvidia how it works' },
  { tab: 'about', section: 'About', label: 'Case', description: 'Lights and screens switch through L-Connect 3 on this PC, so it must be running.', keywords: 'lian li l-connect how it works' },
  { tab: 'about', section: 'About', label: 'Privacy', description: 'Stagehand sends nothing about what you play. Lyrics reach it from Spotify on this PC.', keywords: 'data network lookup how it works' },
];

const tokensOf = (text: string) => text.toLowerCase().split(/\s+/).filter(Boolean);

export function searchSettings(query: string, tabs: Map<SettingsTab, string>, available: (entry: SettingsEntry) => boolean) {
  const words = tokensOf(query);
  if (words.length === 0) return [];
  return settingsIndex
    .filter((entry) => tabs.has(entry.tab) && available(entry))
    .map((entry) => {
      const label = entry.label.toLowerCase();
      const secondary = `${entry.section} ${tabs.get(entry.tab)} ${entry.keywords ?? ''}`.toLowerCase();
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
