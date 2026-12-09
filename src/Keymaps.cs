using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Stagehand
{
    sealed class SavedKeymap
    {
        public string Id = "";
        public string Name = "";
        public string Saved = "";
        public ushort[] Keymap = new ushort[0];
        public ushort[] Encoders = null;
    }

    sealed class KeymapLibrary
    {
        public List<SavedKeymap> Keymaps = new List<SavedKeymap>();

        public const string FileName = "keymaps.json";
        static readonly string FilePath = Path.Combine(Log.DataDir, FileName);

        public static KeymapLibrary Load() => File.Exists(FilePath) ? DataFile.Read(FilePath, Parse) : new KeymapLibrary();

        public static KeymapLibrary Parse(string text)
        {
            var library = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<KeymapLibrary>(text);
            foreach (var saved in library.Keymaps) Validate(saved);
            return library;
        }

        public void Save() => DataFile.Write(FilePath, new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(this));

        public SavedKeymap Find(string id) => Keymaps.FirstOrDefault(saved => saved.Id == id) ?? throw new InvalidOperationException("That keymap no longer exists.");

        static void Validate(SavedKeymap saved)
        {
            if (saved.Keymap == null || saved.Keymap.Length == 0 || saved.Keymap.Length % (ViaKeyboard.Rows * ViaKeyboard.Columns) != 0) throw new InvalidOperationException("The keymap \"" + saved.Name + "\" doesn't fit this keyboard.");
            if (saved.Encoders != null && saved.Encoders.Length != saved.Keymap.Length / (ViaKeyboard.Rows * ViaKeyboard.Columns) * ViaKeyboard.Encoders * 2) throw new InvalidOperationException("The knob keys of \"" + saved.Name + "\" don't fit this keyboard.");
            foreach (var keycode in saved.Keymap.Concat(saved.Encoders ?? new ushort[0])) SettingsWindow.Keycode(keycode);
        }

        string CheckedName(string name, string except)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new InvalidOperationException("A keymap needs a name.");
            if (Keymaps.Any(saved => saved.Id != except && string.Equals(saved.Name, name, StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("There is already a keymap called " + name + ".");
            return name;
        }

        public static KeymapLibrary Add(string name, ushort[] keymap, ushort[] encoders)
        {
            var library = Load();
            var saved = new SavedKeymap { Id = Guid.NewGuid().ToString("N").Substring(0, 8), Name = library.CheckedName(name, ""), Saved = DateTime.UtcNow.ToString("o"), Keymap = keymap, Encoders = encoders };
            Validate(saved);
            library.Keymaps.Add(saved);
            library.Save();
            return library;
        }

        public static KeymapLibrary Rename(string id, string name)
        {
            var library = Load();
            var saved = library.Find(id);
            saved.Name = library.CheckedName(name, id);
            library.Save();
            return library;
        }

        public static KeymapLibrary Delete(string id)
        {
            var library = Load();
            library.Keymaps.Remove(library.Find(id));
            library.Save();
            return library;
        }
    }
}
