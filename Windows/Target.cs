using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace AppOpening
{
    internal sealed class Target
    {
        internal readonly string Exe;
        readonly string profile;
        readonly Profile definition;
        readonly int sourcePid;
        internal Target(Profile definition, int pid = 0)
        {
            this.definition = definition;
            Exe = definition.Exe;
            sourcePid = pid;
            profile = definition.Web ? Profiles.BrowserProfile : null;
        }
        internal void Launch()
        {
            if (!string.IsNullOrEmpty(definition.StoreId))
            {
                using (Process.Start("explorer.exe", @"shell:AppsFolder\" + definition.StoreId)) { }
                return;
            }
            var args = profile == null ? definition.Arguments : "--user-data-dir=\"" + profile + "\" --no-first-run --app=https://gemini.google.com/app";
            using (Process.Start(new ProcessStartInfo(Exe, args ?? "")
            {
                WorkingDirectory = string.IsNullOrEmpty(definition.Directory) ? Path.GetDirectoryName(Exe) : definition.Directory,
                UseShellExecute = true
            })) { }
        }

        // Called on a worker thread. Match the executable and (for Edge) our private app profile.
        internal IntPtr FindWindow()
        {
            if (string.IsNullOrEmpty(Exe) && !definition.IsPackagedChatGPT) return IntPtr.Zero;
            var ids = new HashSet<int>();
            if (definition.IsPackagedChatGPT)
            {
                // Child programs can inherit a package identity. Only the client's own
                // process may supply its window, including during a PID-bound handoff.
                foreach (var process in Process.GetProcessesByName("ChatGPT")) using (process)
                    if ((sourcePid == 0 || process.Id == sourcePid) && Native.HasAppId(process.Id, definition.StoreId))
                        ids.Add(process.Id);
            }
            if (profile != null)
            {
                using (var query = new ManagementObjectSearcher("SELECT ProcessId,ExecutablePath,CommandLine FROM Win32_Process WHERE Name='msedge.exe'"))
                using (var rows = query.Get())
                {
                    foreach (ManagementObject row in rows) using (row)
                        {
                            var cmd = row["CommandLine"] as string ?? "";
                            if (String.Equals(row["ExecutablePath"] as string, Exe, StringComparison.OrdinalIgnoreCase) &&
                                cmd.IndexOf("--user-data-dir=\"" + profile + "\"", StringComparison.OrdinalIgnoreCase) >= 0)
                                ids.Add(Convert.ToInt32(row["ProcessId"]));
                        }
                }
            }
            // FinalShell 4.x starts its GUI in its bundled JVM. Track the GUI process
            // for the whole session, even if the launcher exits or the help window opens.
            bool finalShellJvm = false;
            if (profile == null && !definition.IsPackagedChatGPT)
            {
                if (String.Equals(Path.GetFileName(Exe), "finalshell.exe", StringComparison.OrdinalIgnoreCase))
                {
                    var bin = Path.Combine(Path.GetDirectoryName(Exe), "jre", "bin");
                    foreach (var name in new[] { "java.exe", "javaw.exe" })
                    {
                        var host = Path.Combine(bin, name);
                        if (!File.Exists(host)) continue;
                        finalShellJvm = true;
                        AddMatchingProcesses(ids, host);
                    }
                }
                if (!finalShellJvm) AddMatchingProcesses(ids, Exe);
            }
            IntPtr result = IntPtr.Zero;
            Native.EnumWindows(delegate (IntPtr h, IntPtr unused)
            {
                int pid;
                Native.GetWindowThreadProcessId(h, out pid);
                Native.Rect box;
                if ((sourcePid == 0 || sourcePid == pid) && ids.Contains(pid) && Native.IsWindowVisible(h) && Native.GetWindow(h, 4) == IntPtr.Zero &&
                    Native.GetWindowTextLength(h) > 0 && Native.GetWindowRect(h, out box) &&
                    (Native.IsIconic(h) || (box.Right > box.Left && box.Bottom > box.Top)))
                {
                    if (finalShellJvm)
                    {
                        var title = new StringBuilder(256);
                        Native.GetWindowText(h, title, title.Capacity);
                        if (title.ToString().IndexOf("FinalShell", StringComparison.OrdinalIgnoreCase) < 0) return true;
                    }
                    result = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return result;
        }

        static void AddMatchingProcesses(HashSet<int> ids, string exe)
        {
            foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe))) using (process)
            {
                try
                {
                    if (String.Equals(process.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase)) ids.Add(process.Id);
                }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            }
        }
    }

    internal static class Native
    {
        [DllImport("kernel32")]
        static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetApplicationUserModelId(Microsoft.Win32.SafeHandles.SafeProcessHandle process, ref uint length, StringBuilder appId);
        internal static bool HasAppId(int pid, string expected)
        {
            const uint queryLimitedInformation = 0x1000;
            using (var process = OpenProcess(queryLimitedInformation, false, pid))
            {
                if (process.IsInvalid) return false;
                var appId = new StringBuilder(expected.Length + 1);
                uint length = (uint)appId.Capacity;
                return GetApplicationUserModelId(process, ref length, appId) == 0 &&
                    string.Equals(expected, appId.ToString(), StringComparison.OrdinalIgnoreCase);
            }
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FileInfo
        {
            public IntPtr icon;
            public int index;
            public uint attributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string displayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string typeName;
        }
        [DllImport("shell32", CharSet = CharSet.Unicode)]
        static extern int SHParseDisplayName(string name, IntPtr bind, out IntPtr item, uint requested, IntPtr attributes);
        [DllImport("shell32", EntryPoint = "SHGetFileInfoW")]
        static extern IntPtr GetShellIcon(IntPtr item, uint attrs, out FileInfo info, uint size, uint flags);
        [DllImport("user32")] static extern bool DestroyIcon(IntPtr icon);
        internal static System.Windows.Media.ImageSource IconFor(Profile p)
        {
            var name = p.StoreId == null ? p.Exe : @"shell:AppsFolder\" + p.StoreId;
            IntPtr item;
            if (SHParseDisplayName(name, IntPtr.Zero, out item, 0, IntPtr.Zero) != 0) return null;
            try
            {
                FileInfo info;
                if (GetShellIcon(item, 0, out info, (uint)Marshal.SizeOf(typeof(FileInfo)), 0x108) == IntPtr.Zero || info.icon == IntPtr.Zero) return null;
                try
                {
                    return System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(info.icon, System.Windows.Int32Rect.Empty,
                        System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                }
                finally { DestroyIcon(info.icon); }
            }
            finally { Marshal.FreeCoTaskMem(item); }
        }
        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
        [DllImport("kernel32")] static extern bool FreeLibrary(IntPtr module);
        [DllImport("kernel32", EntryPoint = "FindResourceW")] static extern IntPtr FindResource(IntPtr module, IntPtr name, IntPtr type);
        [DllImport("kernel32")] static extern IntPtr LoadResource(IntPtr module, IntPtr resource);
        [DllImport("kernel32")] static extern IntPtr LockResource(IntPtr resource);
        [DllImport("kernel32")] static extern uint SizeofResource(IntPtr module, IntPtr resource);
        internal static bool RequiresElevation(string file)
        {
            // Map the manifest as data without running code from the selected application.
            var module = LoadLibraryEx(file, IntPtr.Zero, 2);
            if (module == IntPtr.Zero) return true;
            try
            {
                var resource = FindResource(module, (IntPtr)1, (IntPtr)24);
                if (resource == IntPtr.Zero) return false;
                var length = SizeofResource(module, resource);
                if (length == 0 || length > 1024 * 1024) return true;
                var data = LockResource(LoadResource(module, resource));
                if (data == IntPtr.Zero) return true;
                var bytes = new byte[length];
                Marshal.Copy(data, bytes, 0, bytes.Length);
                using (var stream = new MemoryStream(bytes))
                using (var reader = System.Xml.XmlReader.Create(stream))
                {
                    while (reader.Read()) if (reader.NodeType == System.Xml.XmlNodeType.Element && reader.LocalName == "requestedExecutionLevel")
                            return reader.GetAttribute("level") != "asInvoker";
                }
                return false;
            }
            catch (System.Xml.XmlException) { return true; }
            finally { FreeLibrary(module); }
        }
        internal delegate bool Visit(IntPtr h, IntPtr arg);
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { internal int Left, Top, Right, Bottom; }
        [DllImport("user32")] internal static extern bool EnumWindows(Visit cb, IntPtr arg);
        [DllImport("user32")] internal static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32")] internal static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32")] internal static extern bool IsIconic(IntPtr h);
        [DllImport("user32")] internal static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32", CharSet = CharSet.Unicode)] internal static extern int GetWindowText(IntPtr h, StringBuilder title, int capacity);
        [DllImport("user32")] internal static extern bool GetWindowRect(IntPtr h, out Rect rect);
        [DllImport("user32")] internal static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32")] internal static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32")] internal static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32")] internal static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32")] internal static extern bool SetLayeredWindowAttributes(IntPtr h, uint color, byte alpha, uint flags);
    }
}
