using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Stagehand
{
    sealed class WallpaperInfo
    {
        public string File = "";
        public string Title = "";
        public string Type = "";
        public string PreviewPath;
    }

    static class WallpaperEngine
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DisplayDevice
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice info, uint flags);

        const string WorkshopContent = @"steamapps\workshop\content\431960";
        const string EngineFolder = @"steamapps\common\wallpaper_engine";
        const uint GetDeviceInterfaceName = 1;
        static readonly string[] PreviewExtensions = { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp" };
        static List<WallpaperInfo> cached;
        static DateTime cachedAt;

        static IEnumerable<string> SteamLibraries()
        {
            var steam = (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string)?.Replace('/', '\\')
                        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
            var libraries = new List<string> { steam };
            var index = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
            if (File.Exists(index))
                libraries.AddRange(Regex.Matches(File.ReadAllText(index), "\"path\"\\s+\"([^\"]+)\"").Cast<Match>().Select(match => match.Groups[1].Value.Replace(@"\\", @"\")));
            return libraries.Distinct(StringComparer.OrdinalIgnoreCase);
        }

        public static string Executable() => SteamLibraries().Select(library => Path.Combine(library, EngineFolder, "wallpaper64.exe")).FirstOrDefault(File.Exists);

        public static bool IsRunning => Process.GetProcessesByName("wallpaper64").Length + Process.GetProcessesByName("wallpaper32").Length > 0;

        static IEnumerable<string> ProjectFolders()
        {
            var folders = new List<string>();
            foreach (var library in SteamLibraries())
            {
                var content = Path.Combine(library, WorkshopContent);
                if (Directory.Exists(content)) folders.AddRange(Directory.GetDirectories(content));
                var mine = Path.Combine(library, EngineFolder, @"projects\myprojects");
                if (Directory.Exists(mine)) folders.AddRange(Directory.GetDirectories(mine));
            }
            return folders;
        }

        public static List<WallpaperInfo> List()
        {
            if (cached != null && (DateTime.UtcNow - cachedAt).TotalSeconds < 30) return cached;
            var serializer = new JavaScriptSerializer();
            var found = new List<WallpaperInfo>();
            foreach (var folder in ProjectFolders())
            {
                var file = Path.Combine(folder, "project.json");
                if (!File.Exists(file)) continue;
                Dictionary<string, object> project;
                try
                {
                    project = serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(file, Encoding.UTF8));
                }
                catch (ArgumentException error)
                {
                    Log.Write("wallpaper " + file + ": " + error.Message);
                    continue;
                }
                var preview = project.TryGetValue("preview", out var name) && name is string previewName ? Path.GetFullPath(Path.Combine(folder, previewName)) : null;
                found.Add(new WallpaperInfo
                {
                    File = file,
                    Title = project.TryGetValue("title", out var title) && title is string text && text != "" ? text : Path.GetFileName(folder),
                    Type = project.TryGetValue("type", out var type) && type is string kind ? kind.ToLowerInvariant() : "preset",
                    PreviewPath = preview != null && preview.StartsWith(folder, StringComparison.OrdinalIgnoreCase) && PreviewExtensions.Contains(Path.GetExtension(preview).ToLowerInvariant()) && File.Exists(preview) ? preview : null
                });
            }
            cachedAt = DateTime.UtcNow;
            return cached = found.OrderBy(wallpaper => wallpaper.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public static WallpaperInfo Find(string projectFile) =>
            List().FirstOrDefault(wallpaper => string.Equals(wallpaper.File, projectFile, StringComparison.OrdinalIgnoreCase));

        static Dictionary<string, object> Section(Dictionary<string, object> parent, params string[] path)
        {
            foreach (var key in path) parent = (Dictionary<string, object>)parent[key];
            return parent;
        }

        static Dictionary<string, object> Config(string executable)
        {
            var raw = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, object>>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(executable), "config.json"), Encoding.UTF8));
            return raw.Values.OfType<Dictionary<string, object>>().First(profile => profile.ContainsKey("general"));
        }

        static string InterfacePath(Forms.Screen screen)
        {
            var monitor = new DisplayDevice { Size = Marshal.SizeOf(typeof(DisplayDevice)) };
            return EnumDisplayDevices(screen.DeviceName, 0, ref monitor, GetDeviceInterfaceName) ? monitor.DeviceId : null;
        }

        public static int? MonitorOf(string executable, Forms.Screen screen)
        {
            var map = Section(Config(executable), "general", "user", "monitormap");
            string Key(string windowsName) => windowsName?.Replace('\\', '/');
            var key = new[] { Key(InterfacePath(screen)), Key(screen.DeviceName) }
                .FirstOrDefault(candidate => candidate != null && map.Keys.Any(existing => string.Equals(existing, candidate, StringComparison.OrdinalIgnoreCase)));
            if (key == null) return null;
            var entry = (Dictionary<string, object>)map.First(pair => string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
            return Convert.ToInt32(entry["location"]);
        }

        public static string CurrentWallpaper(string executable, int monitor)
        {
            var selected = Section(Config(executable), "general", "wallpaperconfig", "selectedwallpapers");
            return selected.TryGetValue("Monitor" + monitor, out var entry) ? (string)((Dictionary<string, object>)entry)["file"] : "";
        }

        public static string ProjectOf(string file)
        {
            var project = file.Substring(0, Math.Max(0, file.LastIndexOfAny(new[] { '/', '\\' }))) + "/project.json";
            return File.Exists(project) ? project : file;
        }

        public static void Run(string executable, string arguments)
        {
            Process.Start(new ProcessStartInfo(executable, arguments) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(executable) });
        }
    }

    sealed class CaseWallpaper
    {
        sealed class Takeover
        {
            public int Monitor;
            public string Previous = "";
        }

        static readonly string RestorePath = Path.Combine(Log.DataDir, "wallpaper-restore.json");
        Takeover takeover;
        string applied = "";

        public CaseWallpaper()
        {
            if (File.Exists(RestorePath)) takeover = new JavaScriptSerializer().Deserialize<Takeover>(File.ReadAllText(RestorePath, Encoding.UTF8));
        }

        public void Sync(Forms.Screen screen, string file)
        {
            if (file == "")
            {
                if (takeover != null) Restore();
                return;
            }
            if (screen == null) return;
            var executable = WallpaperEngine.Executable();
            if (executable == null || !WallpaperEngine.IsRunning)
            {
                Log.Write("wallpaper: Wallpaper Engine isn't installed or running");
                return;
            }
            var monitor = WallpaperEngine.MonitorOf(executable, screen);
            if (monitor == null)
            {
                Log.Write("wallpaper: Wallpaper Engine doesn't list " + screen.DeviceName);
                return;
            }
            if (takeover != null && takeover.Monitor != monitor) Restore();
            if (takeover == null)
            {
                takeover = new Takeover { Monitor = monitor.Value, Previous = WallpaperEngine.CurrentWallpaper(executable, monitor.Value) };
                Directory.CreateDirectory(Log.DataDir);
                File.WriteAllText(RestorePath, new JavaScriptSerializer().Serialize(takeover), Encoding.UTF8);
            }
            if (file == applied) return;
            applied = file;
            WallpaperEngine.Run(executable, "-control openWallpaper -file \"" + file + "\" -monitor " + monitor);
        }

        void Restore()
        {
            var executable = WallpaperEngine.Executable();
            if (executable != null && WallpaperEngine.IsRunning)
                WallpaperEngine.Run(executable, takeover.Previous == ""
                    ? "-control closeWallpaper -monitor " + takeover.Monitor
                    : "-control openWallpaper -file \"" + WallpaperEngine.ProjectOf(takeover.Previous) + "\" -monitor " + takeover.Monitor);
            File.Delete(RestorePath);
            takeover = null;
            applied = "";
        }
    }
}
