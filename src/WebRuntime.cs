using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;

namespace Stagehand
{
    static class WebRuntime
    {
        static readonly string Root = Path.Combine(Log.DataDir, "runtime");
        static readonly string[] Libraries = { "Microsoft.Web.WebView2.Core.dll", "Microsoft.Web.WebView2.Wpf.dll", "WebView2Loader.dll" };
        static string folder;

        public static string UiFolder => Path.Combine(Folder, "ui");

        public static string UserDataFolder => Path.Combine(Log.DataDir, "webview");

        public static void ResolveAssemblies()
        {
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                var name = new AssemblyName(e.Name).Name + ".dll";
                return Libraries.Take(2).Contains(name) ? Assembly.LoadFrom(Path.Combine(Folder, name)) : null;
            };
        }

        static string Folder
        {
            get
            {
                if (folder != null) return folder;
                var build = Assembly.GetExecutingAssembly().ManifestModule.ModuleVersionId.ToString("N");
                var target = Path.Combine(Root, build);
                if (!Directory.Exists(target)) Extract(target);
                foreach (var old in Directory.GetDirectories(Root).Where(path => !string.Equals(path, target, StringComparison.OrdinalIgnoreCase)))
                {
                    try { Directory.Delete(old, true); }
                    catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) { Log.Write("runtime cleanup: " + error.Message); }
                }
                return folder = target;
            }
        }

        static void Extract(string target)
        {
            var staging = target + ".partial";
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
            Directory.CreateDirectory(staging);
            var assembly = Assembly.GetExecutingAssembly();
            foreach (var library in Libraries)
                using (var source = assembly.GetManifestResourceStream(library))
                using (var file = File.Create(Path.Combine(staging, library)))
                    source.CopyTo(file);
            using (var source = assembly.GetManifestResourceStream("ui.zip"))
            using (var zip = new ZipArchive(source))
                zip.ExtractToDirectory(Path.Combine(staging, "ui"));
            Directory.Move(staging, target);
        }
    }
}
