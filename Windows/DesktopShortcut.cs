using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace AppOpening
{
    // Shell Link's Unicode interface also supports localized desktop paths on English Windows.
    internal static class DesktopShortcut
    {
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLink { }

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, IntPtr findData, uint flags);
            void GetIDList(out IntPtr item);
            void SetIDList(IntPtr item);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder text, int count);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string path);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int count);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short hotkey);
            void SetHotkey(short hotkey);
            void GetShowCmd(out int show);
            void SetShowCmd(int show);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int count, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr window, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        }

        internal static bool Matches(string file, string target, string arguments)
        {
            var link = (IShellLinkW)new ShellLink();
            try
            {
                ((IPersistFile)link).Load(file, 0);
                var value = new StringBuilder(32768);
                link.GetPath(value, value.Capacity, IntPtr.Zero, 0);
                if (!string.Equals(value.ToString(), target, StringComparison.OrdinalIgnoreCase)) return false;
                value.Clear();
                link.GetArguments(value, value.Capacity);
                return value.ToString() == arguments;
            }
            catch (COMException) { return false; } // Leave unrelated or unreadable shortcuts in place.
            finally { Marshal.FinalReleaseComObject(link); }
        }

        internal static void Save(string file, string target, string arguments, string icon, string description)
        {
            var link = (IShellLinkW)new ShellLink();
            string temporary = Path.Combine(Path.GetDirectoryName(file), Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                link.SetPath(target);
                link.SetArguments(arguments);
                link.SetWorkingDirectory(Path.GetDirectoryName(target));
                if (!string.IsNullOrEmpty(icon)) link.SetIconLocation(icon, 0);
                link.SetDescription(description);
                ((IPersistFile)link).Save(temporary, true);
                File.Move(temporary, file);
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
                File.Delete(temporary);
            }
        }
    }
}
