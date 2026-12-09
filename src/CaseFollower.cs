using System;
using System.Linq;
using System.Windows.Media;

namespace Stagehand
{
    sealed class CaseFollower
    {
        readonly Func<bool> lightsOff;
        readonly Func<GlitchMoment> glitch;
        readonly Func<MusicLights> music;
        readonly Func<AmbientLights> ambient;
        volatile LightingProfile profile;

        public CaseFollower(Func<bool> lightsOff, Func<GlitchMoment> glitch, Func<MusicLights> music, Func<AmbientLights> ambient)
        {
            this.lightsOff = lightsOff;
            this.glitch = glitch;
            this.music = music;
            this.ambient = ambient;
            Reload();
        }

        public bool LightsOff => lightsOff();

        public void Reload() => profile = LightingProfiles.Load().Active;

        public Color[] Frame(int leds, double now, bool followGlitch, bool followMusic, Color fallback, double glitchBase = 0.6)
        {
            var active = profile;
            var source = active?.Devices.Where(candidate => candidate.Included).OrderByDescending(candidate => LightingPayload.IsSoftware(active.EffectOf(candidate))).FirstOrDefault();
            if (source == null) return Solid(fallback, leds);
            var setting = active.EffectOf(source);
            var palette = setting.Colors.Select(colour => (Color)ColorConverter.ConvertFromString(colour)).ToArray();
            var moment = followGlitch ? glitch() : null;
            if (moment != null) return Glitch(moment, palette, setting, leds, glitchBase);
            var beat = followMusic ? music() : null;
            if (beat != null) return Solid(Scale(beat.Shade ?? LightingProfiles.PrimaryColour(active) ?? Colors.White, 0.15 + 0.85 * Math.Min(1, beat.BeatLevel)), leds);
            if (ambient()?.Tone is Color screen) return Solid(screen, leds);
            return Effect(setting, palette, now, leds);
        }

        static Color[] Glitch(GlitchMoment moment, Color[] palette, EffectSetting setting, int leds, double glitchBase)
        {
            var colours = new Color[leds];
            for (var led = 0; led < leds; led++)
            {
                var place = (led + 0.5) / leds;
                var colour = Scale(palette[0], glitchBase);
                if (moment.Tear is Color tear && place >= moment.TearFrom && place <= moment.TearTo) colour = Mix(colour, tear, 0.6);
                if (moment.Strobe is Color strobe && place >= moment.StrobeFrom && place <= moment.StrobeTo) colour = Mix(colour, strobe, 0.95);
                if (moment.Flash is Color flash) colour = Mix(colour, flash, 0.9);
                if (moment.Dark) colour = Scale(colour, 0.12);
                colours[led] = Scale(colour, (setting.Brightness - 1) / 4.0);
            }
            return colours;
        }

        static Color[] Effect(EffectSetting setting, Color[] palette, double now, int leds)
        {
            var turns = now * 0.12 * Math.Pow(1.45, setting.Speed - 3) * (setting.Direction == 1 ? -1 : 1);
            var colours = new Color[leds];
            for (var led = 0; led < leds; led++)
            {
                var place = (double)led / leds;
                var colour = palette.Length == 0 ? Hue(setting.Effect == 1 ? place + turns : turns)
                    : setting.Effect == 4 ? Scale(palette[0], 0.5 - 0.5 * Math.Cos(4 * Math.PI * turns))
                    : palette.Length == 1 ? palette[0]
                    : Blend(palette, place + turns);
                colours[led] = Scale(colour, (setting.Brightness - 1) / 4.0);
            }
            return colours;
        }

        public static Color[] Solid(Color colour, int leds) => Enumerable.Repeat(colour, leds).ToArray();

        public static Color Scale(Color colour, double amount) =>
            Color.FromRgb((byte)Math.Round(colour.R * amount), (byte)Math.Round(colour.G * amount), (byte)Math.Round(colour.B * amount));

        internal static Color Mix(Color from, Color to, double amount) =>
            Color.FromRgb((byte)Math.Round(from.R + (to.R - from.R) * amount), (byte)Math.Round(from.G + (to.G - from.G) * amount), (byte)Math.Round(from.B + (to.B - from.B) * amount));

        internal static Color Blend(Color[] palette, double position)
        {
            var at = (position - Math.Floor(position)) * palette.Length;
            var from = (int)at;
            return Mix(palette[from], palette[(from + 1) % palette.Length], at - from);
        }

        internal static Color Hue(double turn)
        {
            var hue = (turn - Math.Floor(turn)) * 6;
            byte Channel(double offset)
            {
                var k = (offset + hue) % 6;
                return (byte)Math.Round(255 * (1 - Math.Max(0, Math.Min(1, Math.Min(k, 4 - k)))));
            }
            return Color.FromRgb(Channel(5), Channel(3), Channel(1));
        }
    }
}
