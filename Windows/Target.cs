using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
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
            if (string.IsNullOrEmpty(Exe)) return IntPtr.Zero;
            var ids = new HashSet<int>();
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
            else
            {
                foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe))) using (process)
                    {
                        try
                        {
                            if (String.Equals(process.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase)) ids.Add(process.Id);
                        }
                        catch (InvalidOperationException) { }
                        catch (System.ComponentModel.Win32Exception) { }
                    }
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
                    result = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return result;
        }
    }

    internal static class Native
    {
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
        [DllImport("user32")] internal static extern bool GetWindowRect(IntPtr h, out Rect rect);
        [DllImport("user32")] internal static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
        [DllImport("user32")] internal static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32")] internal static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32")] internal static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32")] internal static extern int SetWindowLong(IntPtr h, int index, int value);
        [DllImport("user32")] internal static extern bool SetLayeredWindowAttributes(IntPtr h, uint color, byte alpha, uint flags);
    }
}
