using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Stagehand
{
    static class TriggerTypes
    {
        public const string Time = "time", Game = "game", AppRunning = "appRunning", AppFocused = "appFocused", MusicPlaying = "musicPlaying", MusicStopped = "musicStopped", Idle = "idle", GpuHot = "gpuHot", Locked = "locked", AgentWorking = "agentWorking", AgentWaiting = "agentWaiting";

        public static readonly HashSet<string> All = new HashSet<string> { Time, Game, AppRunning, AppFocused, MusicPlaying, MusicStopped, Idle, GpuHot, Locked, AgentWorking, AgentWaiting };
    }

    static class ActionTypes
    {
        public const string Scene = "scene", Profile = "profile", Theme = "theme", LightsOff = "lightsOff", ScreensOff = "screensOff", Colour = "colour", PulseRed = "pulseRed", Volume = "volume", KeyboardEffect = "keyboardEffect", MicMode = "micMode";

        public static readonly Dictionary<string, string> Channels = new Dictionary<string, string>
        {
            [Scene] = "scene", [Profile] = "look", [Theme] = "look", [LightsOff] = "light", [Colour] = "light", [PulseRed] = "light", [ScreensOff] = "screens", [Volume] = "volume", [KeyboardEffect] = "keyboard", [MicMode] = "mic"
        };
    }

    sealed class RuleTrigger
    {
        public string Type = "";
        public string Start = "22:00";
        public string End = "07:00";
        public string App = "";
        public int Number = 10;
    }

    sealed class RuleAction
    {
        public string Type = "";
        public string Value = "";
    }

    sealed class AutomationRule
    {
        public string Id = "";
        public string Name = "";
        public bool Enabled = true;
        public string Match = "All";
        public List<RuleTrigger> Triggers = new List<RuleTrigger>();
        public List<RuleAction> Actions = new List<RuleAction>();
    }

    sealed class AutomationState
    {
        public List<string> Active = new List<string>();
        public List<string> Covered = new List<string>();

        public const string FileName = "automation-state.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static AutomationState Load() => File.Exists(FilePath) ? DataFile.Read(FilePath, text => new JavaScriptSerializer().Deserialize<AutomationState>(text)) : new AutomationState();

        public void Save() => DataFile.Write(FilePath, new JavaScriptSerializer().Serialize(this));
    }

    sealed class AutomationRules
    {
        public List<AutomationRule> Rules = new List<AutomationRule>();

        public const string FileName = "rules.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static AutomationRules Load()
        {
            if (File.Exists(FilePath)) return DataFile.Read(FilePath, text => new JavaScriptSerializer().Deserialize<AutomationRules>(text));
            var rules = Migrate(File.Exists(Settings.FilePath) ? DataFile.Read(Settings.FilePath, text => new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text)) : new Dictionary<string, object>());
            rules.Save();
            return rules;
        }

        public void Save() => DataFile.Write(FilePath, new JavaScriptSerializer().Serialize(this));

        AutomationRule Find(string id) => Rules.FirstOrDefault(rule => rule.Id == id) ?? throw new InvalidOperationException("That rule no longer exists.");

        public static AutomationRules SaveRule(AutomationRule rule, Settings settings)
        {
            Validate(rule, settings);
            var book = Load();
            if (rule.Id.Length == 0)
            {
                rule.Id = Guid.NewGuid().ToString("N").Substring(0, 8);
                book.Rules.Add(rule);
            }
            else book.Rules[book.Rules.IndexOf(book.Find(rule.Id))] = rule;
            book.Save();
            return book;
        }

        public static AutomationRules Delete(string id)
        {
            var book = Load();
            book.Rules.Remove(book.Find(id));
            book.Save();
            return book;
        }

        public static AutomationRules Reorder(List<string> ids)
        {
            var book = Load();
            if (ids.Count != book.Rules.Count || ids.Distinct().Count() != ids.Count) throw new InvalidOperationException("The rule list changed. Reopen Automations and try again.");
            book.Rules = ids.Select(book.Find).ToList();
            book.Save();
            return book;
        }

        static void Validate(AutomationRule rule, Settings settings)
        {
            rule.Name = rule.Name.Trim();
            if (rule.Name.Length == 0) throw new InvalidOperationException("A rule needs a name.");
            if (rule.Match != "All" && rule.Match != "Any") throw new InvalidOperationException("A rule matches all or any of its triggers.");
            if (rule.Triggers.Count == 0) throw new InvalidOperationException("A rule needs at least one trigger.");
            if (rule.Actions.Count == 0) throw new InvalidOperationException("A rule needs at least one action.");
            foreach (var trigger in rule.Triggers) ValidateTrigger(trigger);
            var channels = rule.Actions.Select(action => ActionTypes.Channels.TryGetValue(action.Type, out var channel) ? channel : throw new InvalidOperationException("Unknown action " + action.Type)).ToList();
            if (channels.Distinct().Count() != channels.Count) throw new InvalidOperationException("A rule can change each of scene, lighting, lights, screens, volume, keyboard and mic only once.");
            var library = LightingProfiles.Load();
            foreach (var action in rule.Actions) ValidateAction(action, settings, library);
        }

        static void ValidateTrigger(RuleTrigger trigger)
        {
            if (!TriggerTypes.All.Contains(trigger.Type)) throw new InvalidOperationException("Unknown trigger " + trigger.Type);
            if (trigger.Type == TriggerTypes.Time && (!TimeSpan.TryParse(trigger.Start, out var start) || !TimeSpan.TryParse(trigger.End, out var end) || start == end)) throw new InvalidOperationException("Pick two different times.");
            if (trigger.Type == TriggerTypes.AppRunning || trigger.Type == TriggerTypes.AppFocused)
            {
                trigger.App = trigger.App.Trim();
                if (trigger.App.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) trigger.App = trigger.App.Substring(0, trigger.App.Length - 4);
                if (trigger.App.Length == 0) throw new InvalidOperationException("Name the program.");
            }
            if (trigger.Type == TriggerTypes.Idle && (trigger.Number < 1 || trigger.Number > 600)) throw new InvalidOperationException("Idle time is 1 to 600 minutes.");
            if (trigger.Type == TriggerTypes.GpuHot && (trigger.Number < 40 || trigger.Number > 110)) throw new InvalidOperationException("The GPU limit is 40 to 110 °C.");
        }

        static void ValidateAction(RuleAction action, Settings settings, LightingProfiles library)
        {
            switch (action.Type)
            {
                case ActionTypes.Scene when settings.Scenes.All(scene => scene.Id != action.Value): throw new InvalidOperationException("That scene no longer exists.");
                case ActionTypes.Profile: library.Find(action.Value); break;
                case ActionTypes.Theme: library.FindTheme(action.Value); break;
                case ActionTypes.Colour:
                    try
                    {
                        System.Windows.Media.ColorConverter.ConvertFromString(action.Value);
                    }
                    catch (FormatException)
                    {
                        throw new InvalidOperationException("Pick a colour.");
                    }
                    break;
                case ActionTypes.Volume when !int.TryParse(action.Value, out var percent) || percent < 0 || percent > 100: throw new InvalidOperationException("Volume is 0 to 100%.");
                case ActionTypes.KeyboardEffect: ParseLook(() => ThemeKeyboard.Parse(action.Value)); break;
                case ActionTypes.MicMode: ParseLook(() => ThemeMic.Parse(action.Value)); break;
            }
        }

        static void ParseLook(Action parse)
        {
            try
            {
                parse();
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException("That keyboard or mic setting isn't valid.");
            }
        }

        static AutomationRules Migrate(Dictionary<string, object> raw)
        {
            T Get<T>(string key, T fallback) => SceneMigration.Get(raw, key, fallback);
            var night = Get("NightEnabled", false);
            var heat = Get("HeatAlert", false);
            var gameScene = Get("SceneGame", Get("GameMode", false) ? "game" : "");
            var gameLighting = Get("GameLighting", false);
            var game = gameScene != "" || gameLighting;
            var gameActions = new List<RuleAction>();
            if (gameScene != "" || !game) gameActions.Add(new RuleAction { Type = ActionTypes.Scene, Value = gameScene == "" ? "game" : gameScene });
            if (gameLighting || !game) gameActions.Add(new RuleAction { Type = ActionTypes.Colour, Value = Get("GameColor", "#9B3DFF") });
            var nightActions = new List<RuleAction>();
            if (Get("NightLights", true)) nightActions.Add(new RuleAction { Type = ActionTypes.LightsOff });
            if (Get("NightScreens", true)) nightActions.Add(new RuleAction { Type = ActionTypes.ScreensOff });
            return new AutomationRules
            {
                Rules = new List<AutomationRule>
                {
                    new AutomationRule
                    {
                        Id = "night", Name = "Night mode", Enabled = night, Actions = nightActions,
                        Triggers = new List<RuleTrigger> { new RuleTrigger { Type = TriggerTypes.Time, Start = Get("NightStart", "01:00"), End = Get("NightEnd", "09:00") } }
                    },
                    new AutomationRule
                    {
                        Id = "heat", Name = "Heat alert", Enabled = heat,
                        Triggers = new List<RuleTrigger> { new RuleTrigger { Type = TriggerTypes.GpuHot, Number = Get("HeatLimit", 85) } },
                        Actions = new List<RuleAction> { new RuleAction { Type = ActionTypes.PulseRed } }
                    },
                    new AutomationRule
                    {
                        Id = "game", Name = "Game mode", Enabled = game, Actions = gameActions,
                        Triggers = new List<RuleTrigger> { new RuleTrigger { Type = TriggerTypes.Game } }
                    }
                }
            };
        }
    }

    sealed class TriggerState
    {
        public TimeSpan Time;
        public bool Game, Locked, MusicPlaying, AgentWorking, AgentWaiting;
        public double IdleMinutes;
        public double? GpuTemperature;
        public string Focused = "";
        public HashSet<string> Running = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    enum LightOverride { None, Off, Colour, Pulse }

    sealed class RuleDecision
    {
        public readonly List<string> Active = new List<string>();
        public readonly List<string> Covered = new List<string>();
        public string Scene = "", Look = "", Colour = "";
        public LightOverride Light = LightOverride.None;
        public bool ScreensOff;
        public int? Volume;
        public ThemeKeyboard Keyboard;
        public ThemeMic Mic;
    }

    sealed class RuleEvaluator
    {
        public const double EnterSeconds = 3, ExitSeconds = 5, GpuEase = 5;

        sealed class Track
        {
            public bool Active, Met;
            public DateTime Since;
        }

        readonly Dictionary<string, Track> tracks = new Dictionary<string, Track>();

        public RuleDecision Evaluate(IEnumerable<AutomationRule> rules, TriggerState state, DateTime now)
        {
            var decision = new RuleDecision();
            var enabled = rules.Where(rule => rule.Enabled).ToList();
            foreach (var gone in tracks.Keys.Except(enabled.Select(rule => rule.Id)).ToList()) tracks.Remove(gone);
            foreach (var rule in enabled)
            {
                if (!tracks.TryGetValue(rule.Id, out var track)) tracks[rule.Id] = track = new Track { Since = now };
                var met = IsMet(rule, state, track.Active);
                if (met != track.Met)
                {
                    track.Met = met;
                    track.Since = now;
                }
                var seconds = (now - track.Since).TotalSeconds;
                if (track.Active ? !met && seconds >= ExitSeconds : met && seconds >= EnterSeconds) track.Active = !track.Active;
                if (!track.Active) continue;
                decision.Active.Add(rule.Id);
                if (!Claim(decision, rule)) decision.Covered.Add(rule.Id);
            }
            return decision;
        }

        static bool Claim(RuleDecision decision, AutomationRule rule)
        {
            var won = false;
            foreach (var action in rule.Actions)
                switch (action.Type)
                {
                    case ActionTypes.Scene when decision.Scene == "":
                        decision.Scene = action.Value;
                        won = true;
                        break;
                    case ActionTypes.Profile when decision.Look == "":
                    case ActionTypes.Theme when decision.Look == "":
                        decision.Look = action.Type + ":" + action.Value;
                        won = true;
                        break;
                    case ActionTypes.LightsOff when decision.Light == LightOverride.None:
                        decision.Light = LightOverride.Off;
                        won = true;
                        break;
                    case ActionTypes.Colour when decision.Light == LightOverride.None:
                        decision.Light = LightOverride.Colour;
                        decision.Colour = action.Value;
                        won = true;
                        break;
                    case ActionTypes.PulseRed when decision.Light == LightOverride.None:
                        decision.Light = LightOverride.Pulse;
                        won = true;
                        break;
                    case ActionTypes.ScreensOff:
                        decision.ScreensOff = true;
                        won = true;
                        break;
                    case ActionTypes.Volume when decision.Volume == null:
                        decision.Volume = int.Parse(action.Value);
                        won = true;
                        break;
                    case ActionTypes.KeyboardEffect when decision.Keyboard == null:
                        decision.Keyboard = ThemeKeyboard.Parse(action.Value);
                        won = true;
                        break;
                    case ActionTypes.MicMode when decision.Mic == null:
                        decision.Mic = ThemeMic.Parse(action.Value);
                        won = true;
                        break;
                }
            return won;
        }

        static bool IsMet(AutomationRule rule, TriggerState state, bool active)
        {
            Func<RuleTrigger, bool> holds = trigger => Holds(trigger, state, active);
            return rule.Triggers.Count > 0 && (rule.Match == "Any" ? rule.Triggers.Any(holds) : rule.Triggers.All(holds));
        }

        static bool Holds(RuleTrigger trigger, TriggerState state, bool active)
        {
            switch (trigger.Type)
            {
                case TriggerTypes.Time: return InWindow(state.Time, TimeSpan.Parse(trigger.Start), TimeSpan.Parse(trigger.End));
                case TriggerTypes.Game: return state.Game;
                case TriggerTypes.AppRunning: return state.Running.Contains(trigger.App);
                case TriggerTypes.AppFocused: return string.Equals(state.Focused, trigger.App, StringComparison.OrdinalIgnoreCase);
                case TriggerTypes.MusicPlaying: return state.MusicPlaying;
                case TriggerTypes.MusicStopped: return !state.MusicPlaying;
                case TriggerTypes.Idle: return state.IdleMinutes >= trigger.Number;
                case TriggerTypes.GpuHot: return state.GpuTemperature.HasValue && (active ? state.GpuTemperature > trigger.Number - GpuEase : state.GpuTemperature >= trigger.Number);
                case TriggerTypes.Locked: return state.Locked;
                case TriggerTypes.AgentWorking: return state.AgentWorking;
                case TriggerTypes.AgentWaiting: return state.AgentWaiting;
                default: throw new InvalidOperationException("Unknown trigger " + trigger.Type);
            }
        }

        static bool InWindow(TimeSpan now, TimeSpan start, TimeSpan end) => start <= end ? now >= start && now < end : now >= start || now < end;
    }

    enum SwitchStep { None, TurnOff, TurnOn }

    sealed class RuleSwitch
    {
        public bool Owned;
        bool yielded;

        public bool Resting => !Owned && !yielded;

        public SwitchStep Next(bool wanted, bool isOff)
        {
            if (Owned && !isOff)
            {
                Owned = false;
                yielded = true;
            }
            if (!wanted) yielded = false;
            if (wanted && !isOff && !yielded) return SwitchStep.TurnOff;
            return !wanted && Owned ? SwitchStep.TurnOn : SwitchStep.None;
        }
    }

    enum LookStep { None, Apply, Restore }

    sealed class LookTracker
    {
        public const double HoldSeconds = 120;
        const string ThemePrefix = "theme:";
        string yielded = "", expectedTheme = "", expectedProfile = "";
        DateTime holdUntil = DateTime.MinValue;

        public string Applied { get; private set; } = "";
        public string BaseTheme { get; private set; } = "";
        public string BaseProfile { get; private set; } = "";
        public bool ThemeTouched { get; private set; }
        public bool Idle => Applied == "" && yielded == "";

        public LookStep Next(string wanted, string activeTheme, string activeProfile, DateTime now)
        {
            if (Applied != "" && (activeTheme != expectedTheme || activeProfile != expectedProfile))
            {
                Applied = "";
                ThemeTouched = false;
                yielded = wanted;
            }
            if (wanted != yielded) yielded = "";
            var changesScreenMode = ThemeTouched || wanted.StartsWith(ThemePrefix, StringComparison.Ordinal);
            if (wanted == Applied || (wanted != "" && wanted == yielded) || (changesScreenMode && now < holdUntil)) return LookStep.None;
            if (wanted == "") return LookStep.Restore;
            if (Applied == "")
            {
                BaseTheme = activeTheme;
                BaseProfile = activeProfile;
            }
            return LookStep.Apply;
        }

        public void Hold(DateTime now) => holdUntil = now.AddSeconds(HoldSeconds);

        public void Set(string look, string activeTheme, string activeProfile)
        {
            Applied = look;
            ThemeTouched = look != "" && (ThemeTouched || look.StartsWith(ThemePrefix, StringComparison.Ordinal));
            expectedTheme = activeTheme;
            expectedProfile = activeProfile;
        }
    }
}
