using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;

namespace Stagehand
{
    static class Backup
    {
        sealed class Part
        {
            public string Id = "", Entry = "", Label = "";
            public Func<string, object> Parse;
            public Func<Settings, object> Current;
            public Action<object, Settings> Restore;
        }

        const string ManifestEntry = "manifest.json";
        const long MaxEntryBytes = 32 * 1024 * 1024;
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static readonly Dictionary<string, string> Areas = new Dictionary<string, string>
        {
            ["Scenes"] = "Scenes", ["Profiles"] = "Lighting profiles", ["Themes"] = "Themes", ["Rules"] = "Automation rules", ["Keymaps"] = "Keymaps"
        };

        static readonly Part[] Parts =
        {
            new Part
            {
                Id = "settings", Entry = "settings.json", Label = "Settings and scenes",
                Parse = text => Settings.Parse(text),
                Current = settings => settings,
                Restore = (data, settings) =>
                {
                    settings.CopyFrom((Settings)data);
                    settings.Save();
                }
            },
            new Part
            {
                Id = "lighting", Entry = LightingProfiles.FileName, Label = "Lighting profiles and themes",
                Parse = text =>
                {
                    var library = Json.Deserialize<LightingProfiles>(text);
                    foreach (var profile in library.Profiles) LightingPayload.Validate(profile);
                    return library;
                },
                Current = settings => LightingProfiles.Load(),
                Restore = (data, settings) => ((LightingProfiles)data).Save()
            },
            new Part
            {
                Id = "rules", Entry = AutomationRules.FileName, Label = "Automation rules",
                Parse = text =>
                {
                    var book = Json.Deserialize<AutomationRules>(text);
                    foreach (var rule in book.Rules)
                        if (rule.Triggers.Any(trigger => !TriggerTypes.All.Contains(trigger.Type)) || rule.Actions.Any(action => !ActionTypes.Channels.ContainsKey(action.Type))) throw new InvalidOperationException("The rule \"" + rule.Name + "\" uses something this version doesn't know.");
                    return book;
                },
                Current = settings => AutomationRules.Load(),
                Restore = (data, settings) => ((AutomationRules)data).Save()
            },
            new Part
            {
                Id = "keymaps", Entry = KeymapLibrary.FileName, Label = "Keyboard keymaps",
                Parse = text => KeymapLibrary.Parse(text),
                Current = settings => KeymapLibrary.Load(),
                Restore = (data, settings) => ((KeymapLibrary)data).Save()
            }
        };

        static Dictionary<string, object> pending;

        public static bool Export(Window owner, Settings settings)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Back up Stagehand", Filter = "Stagehand backup|*.zip", FileName = "Stagehand backup " + DateTime.Now.ToString("yyyy-MM-dd") + ".zip" };
            if (dialog.ShowDialog(owner) != true) return false;
            using (var zip = new ZipArchive(File.Create(dialog.FileName), ZipArchiveMode.Create))
            {
                Write(zip, ManifestEntry, Json.Serialize(new Dictionary<string, string> { ["App"] = "Stagehand", ["Version"] = Installer.Version, ["Created"] = DateTime.UtcNow.ToString("o") }));
                foreach (var part in Parts) Write(zip, part.Entry, Json.Serialize(part.Current(settings)));
            }
            return true;
        }

        public static Dictionary<string, object> Open(Window owner, Settings settings)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Restore a Stagehand backup", Filter = "Stagehand backup|*.zip" };
            if (dialog.ShowDialog(owner) != true) return null;
            var parsed = new Dictionary<string, object>();
            var created = "";
            try
            {
                using (var zip = ZipFile.OpenRead(dialog.FileName))
                {
                    var manifest = Json.Deserialize<Dictionary<string, string>>(Read(zip.GetEntry(ManifestEntry) ?? throw new InvalidOperationException("That file isn't a Stagehand backup.")));
                    if (!manifest.TryGetValue("App", out var app) || app != "Stagehand") throw new InvalidOperationException("That file isn't a Stagehand backup.");
                    manifest.TryGetValue("Created", out created);
                    foreach (var part in Parts)
                        if (zip.GetEntry(part.Entry) is ZipArchiveEntry entry)
                            try
                            {
                                parsed[part.Id] = part.Parse(Read(entry));
                            }
                            catch (ArgumentException error)
                            {
                                throw new InvalidOperationException("The backup's " + part.Label.ToLowerInvariant() + " are damaged: " + error.Message);
                            }
                }
            }
            catch (InvalidDataException)
            {
                throw new InvalidOperationException("That file isn't a Stagehand backup.");
            }
            if (parsed.Count == 0) throw new InvalidOperationException("That backup holds nothing Stagehand can restore.");
            pending = parsed;
            return new Dictionary<string, object>
            {
                ["name"] = Path.GetFileName(dialog.FileName),
                ["created"] = created,
                ["parts"] = Parts.Where(part => parsed.ContainsKey(part.Id)).Select(part => new Dictionary<string, object>
                {
                    ["id"] = part.Id,
                    ["label"] = part.Label,
                    ["changes"] = Diff(Raw(part.Current(settings)), Raw(parsed[part.Id]))
                }).ToList()
            };
        }

        public static void Restore(Settings settings, List<string> ids)
        {
            if (pending == null) throw new InvalidOperationException("Choose a backup first.");
            var chosen = Parts.Where(part => ids.Contains(part.Id) && pending.ContainsKey(part.Id)).ToList();
            if (chosen.Count == 0) throw new InvalidOperationException("Pick something to restore.");
            foreach (var part in chosen) part.Restore(pending[part.Id], settings);
            pending = null;
        }

        static void Write(ZipArchive zip, string name, string text)
        {
            using (var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false))) writer.Write(text);
        }

        static string Read(ZipArchiveEntry entry)
        {
            if (entry.Length > MaxEntryBytes) throw new InvalidOperationException("That backup is too large.");
            using (var reader = new StreamReader(entry.Open(), Encoding.UTF8)) return reader.ReadToEnd();
        }

        static Dictionary<string, object> Raw(object value) => Json.Deserialize<Dictionary<string, object>>(Json.Serialize(value));

        static Dictionary<string, Dictionary<string, object>> Items(object value) =>
            value is ArrayList list && list.Cast<object>().All(item => item is Dictionary<string, object> entry && entry.ContainsKey("Id"))
                ? list.Cast<Dictionary<string, object>>().GroupBy(entry => Convert.ToString(entry["Id"])).ToDictionary(group => group.Key, group => group.First())
                : null;

        static string NameOf(string id, Dictionary<string, object> entry) => entry.TryGetValue("Name", out var name) && !string.IsNullOrWhiteSpace(name as string) ? (string)name : id;

        static List<Dictionary<string, object>> Diff(Dictionary<string, object> current, Dictionary<string, object> incoming)
        {
            var changes = new List<Dictionary<string, object>>();
            var settingNames = new List<string>();
            foreach (var key in current.Keys.Union(incoming.Keys))
            {
                current.TryGetValue(key, out var was);
                incoming.TryGetValue(key, out var now);
                var oldItems = Items(was);
                var newItems = Items(now);
                if ((oldItems == null && was != null) || (newItems == null && now != null) || (oldItems == null && newItems == null))
                {
                    if (Json.Serialize(was) != Json.Serialize(now)) settingNames.Add(key);
                    continue;
                }
                oldItems = oldItems ?? new Dictionary<string, Dictionary<string, object>>();
                newItems = newItems ?? new Dictionary<string, Dictionary<string, object>>();
                var added = newItems.Where(item => !oldItems.ContainsKey(item.Key)).Select(item => NameOf(item.Key, item.Value)).ToList();
                var removed = oldItems.Where(item => !newItems.ContainsKey(item.Key)).Select(item => NameOf(item.Key, item.Value)).ToList();
                var changed = newItems.Where(item => oldItems.TryGetValue(item.Key, out var before) && Json.Serialize(before) != Json.Serialize(item.Value)).Select(item => NameOf(item.Key, item.Value)).ToList();
                if (added.Count + removed.Count + changed.Count > 0)
                    changes.Add(new Dictionary<string, object> { ["area"] = Areas.TryGetValue(key, out var area) ? area : key, ["added"] = added, ["removed"] = removed, ["changed"] = changed });
            }
            if (settingNames.Count > 0)
                changes.Insert(0, new Dictionary<string, object> { ["area"] = "Values", ["added"] = new List<string>(), ["removed"] = new List<string>(), ["changed"] = settingNames });
            return changes;
        }
    }
}
