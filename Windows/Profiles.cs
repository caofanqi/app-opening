using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace AppOpening
{
    public sealed class Profile
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name, Exe, Arguments, Directory, StoreId;
        public string Movie = "gemini-classic";
        public bool Watch, Web, ManualOnly;
        public long WatchFromUtc;
        // The packaged ChatGPT desktop client owns its top-level window directly.
        internal bool IsPackagedChatGPT { get { return string.Equals(StoreId, "OpenAI.Codex_2p2nqsd0c76g0!App", StringComparison.OrdinalIgnoreCase); } }
        public bool CanWatch { get { return !Web && !ManualOnly && (string.IsNullOrEmpty(StoreId) || IsPackagedChatGPT) && string.IsNullOrEmpty(Arguments); } }
        public string Identity { get { return StoreId ?? (Exe + (Web ? "|gemini-web" : "")); } }
        internal string CreateShortcut(string desktop)
        {
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            var name = string.Join("_", Name.Split(Path.GetInvalidFileNameChars())) + "（先播动画）";
            var arguments = "--intro \"" + Identity + "\"";
            for (int index = 1; ; index++)
            {
                string file = Path.Combine(desktop, name + (index == 1 ? "" : " (" + index + ")") + ".lnk");
                dynamic link = ((dynamic)shell).CreateShortcut(file);
                if (File.Exists(file))
                {
                    if (string.Equals((string)link.TargetPath, Profiles.Program, StringComparison.OrdinalIgnoreCase) &&
                        (string)link.Arguments == arguments) return file;
                    continue;
                }
                link.TargetPath = Profiles.Program;
                link.Arguments = arguments;
                link.WorkingDirectory = Path.GetDirectoryName(Profiles.Program);
                if (!string.IsNullOrEmpty(Exe)) link.IconLocation = Exe + ",0";
                link.Description = "先显示动画，同时启动 " + Name;
                link.Save();
                return file;
            }
        }
        public string MoviePath
        {
            get
            {
                return Path.IsPathRooted(Movie) ? Movie :
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Media", "Presets", Movie + ".mp4");
            }
        }
    }

    public sealed class Profiles
    {
        internal const string Key = @"Software\Bozi\App Opening";
        internal static string Program { get { return typeof(Profiles).Assembly.Location; } }
        internal static string BrowserProfile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "App Opening", "Gemini Browser"); } }
        public List<Profile> Apps = new List<Profile>();
        public List<string> Removed = new List<string>();
        public bool Imported;
        static readonly XmlSerializer Serializer = new XmlSerializer(typeof(Profiles));
        internal static Profiles Read()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(Key))
            {
                var xml = key == null ? null : key.GetValue("Profiles") as string;
                if (xml == null) return new Profiles();
                using (var reader = new StringReader(xml)) return (Profiles)Serializer.Deserialize(reader);
            }
        }
        internal void Write()
        {
            using (var writer = new StringWriter())
            using (var key = Registry.CurrentUser.CreateSubKey(Key))
            {
                Serializer.Serialize(writer, this);
                key.SetValue("Profiles", writer.ToString());
            }
        }
        internal Profile Add(Profile p)
        {
            var existing = Apps.FirstOrDefault(a => String.Equals(a.Identity, p.Identity, StringComparison.OrdinalIgnoreCase));
            if (existing != null) return existing;
            Removed.RemoveAll(x => String.Equals(x, p.Identity, StringComparison.OrdinalIgnoreCase));
            string client = p.StoreId == null ? Path.GetFileNameWithoutExtension(p.Exe) : p.Name;
            switch (client?.ToLowerInvariant())
            {
                case "codex":
                case "chatgpt":
                    p.Movie = "codex-silver-rain";
                    break;
                case "deepseek harness":
                case "dsh":
                    p.Movie = "dsh-whale-rain";
                    break;
                case "claude":
                    p.Movie = "claude-pencil";
                    break;
            }
            Apps.Add(p);
            return p;
        }
        internal static Profile FromFile(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file), args = null, dir = null;
            if (String.Equals(Path.GetExtension(file), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                dynamic link = shell.CreateShortcut(file);
                file = Environment.ExpandEnvironmentVariables((string)link.TargetPath);
                args = (string)link.Arguments;
                dir = Environment.ExpandEnvironmentVariables((string)link.WorkingDirectory);
            }
            if (!File.Exists(file) || !String.Equals(Path.GetExtension(file), ".exe", StringComparison.OrdinalIgnoreCase))
                throw new IOException("请选择可解析为桌面程序的快捷方式或 EXE。");
            file = Path.GetFullPath(file);
            if (String.Equals(file, Program, StringComparison.OrdinalIgnoreCase)) throw new IOException("请选择其他应用。");
            if (String.Equals(dir, Path.GetDirectoryName(file), StringComparison.OrdinalIgnoreCase)) dir = null;
            return new Profile { Name = name, Exe = file, Arguments = args, Directory = dir, ManualOnly = RequiresManualLaunch(file) };
        }
        static bool RequiresManualLaunch(string file)
        {
            var hosts = new[] { "explorer", "cmd", "powershell", "pwsh", "rundll32", "msiexec", "update", "launcher", "msedge_proxy", "chrome_proxy" };
            return hosts.Contains(Path.GetFileNameWithoutExtension(file), StringComparer.OrdinalIgnoreCase)
                || Native.RequiresElevation(file);
        }
        internal void Discover(bool restore = false)
        {
            var presets = new[] { "Claude", "Codex", "ChatGPT", "Gemini", "Antigravity", "DeepSeek Harness" };
            var found = new List<Profile>();
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var roots = new[] { Path.Combine(local, "Programs"), local, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) };
            foreach (var name in presets)
            {
                var candidates = roots.Select(root => Path.Combine(root, name, name + ".exe")).ToList();
                foreach (var menu in new[] { Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms })
                {
                    var start = Environment.GetFolderPath(menu);
                    if (string.IsNullOrEmpty(start)) continue;
                    candidates.Add(Path.Combine(start, name + ".lnk"));
                    candidates.Add(Path.Combine(start, name, name + ".lnk"));
                }
                foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
                    using (var k = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + name + ".exe"))
                        if (k != null && k.GetValue(null) is string) candidates.Insert(0, ((string)k.GetValue(null)).Trim('"'));
                foreach (var file in candidates.Where(File.Exists))
                {
                    try { found.Add(FromFile(file)); break; }
                    catch (IOException) { }
                    catch (System.Runtime.InteropServices.COMException) { }
                }
            }
            try
            {
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                dynamic folder = shell.NameSpace("shell:AppsFolder");
                foreach (dynamic item in folder.Items())
                {
                    string name = item.Name, path = item.Path;
                    if (!presets.Contains(name, StringComparer.OrdinalIgnoreCase) || string.IsNullOrEmpty(path)) continue;
                    if (path.Contains("!")) found.Add(new Profile { Name = name, StoreId = path });
                    else if (File.Exists(path) && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) found.Add(FromFile(path));
                }
            }
            catch (System.Runtime.InteropServices.COMException) { }
            catch (Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { }
            catch (ArgumentNullException) { }
            if (!found.Any(p => p.Name.Equals("Gemini", StringComparison.OrdinalIgnoreCase)))
            {
                var edge = roots.Select(root => Path.Combine(root, @"Microsoft\Edge\Application\msedge.exe")).FirstOrDefault(File.Exists);
                if (edge != null) found.Add(new Profile { Name = "Gemini（网页）", Exe = edge, Web = true });
            }
            foreach (var p in found) if (restore || !Removed.Contains(p.Identity, StringComparer.OrdinalIgnoreCase)) Add(p);
        }
    }
}
