using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Win32;

namespace AppOpening
{
    internal static class Observer
    {
        const string Agent = @"Local\Bozi.AppOpening.Observer";
        internal static string ManualLock(Profile p) { return @"Local\Bozi.AppOpening.Manual." + p.Id; }
        internal static void RecordManualLaunch(Profile profile, DateTime start)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Profiles.Key + @"\Manual"))
                key.SetValue(profile.Id, new[] { start.Ticks.ToString(), DateTime.UtcNow.Ticks.ToString() }, RegistryValueKind.MultiString);
        }
        static bool WasManual(Profile profile, DateTime born)
        {
            Mutex active;
            if (Mutex.TryOpenExisting(ManualLock(profile), out active)) { active.Dispose(); return true; }
            using (var key = Registry.CurrentUser.OpenSubKey(Profiles.Key + @"\Manual"))
            {
                var times = key == null ? null : key.GetValue(profile.Id) as string[];
                long start, end;
                long time = born.ToUniversalTime().Ticks;
                return times != null && times.Length == 2 && long.TryParse(times[0], out start)
                    && long.TryParse(times[1], out end) && time >= start && time <= end;
            }
        }
        internal static void Configure(Profiles config)
        {
            using (var run = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (!config.Apps.Any(p => p.Watch && p.CanWatch)) { run.DeleteValue("BoziAppOpening", false); return; }
                run.SetValue("BoziAppOpening", "\"" + Profiles.Program + "\" --observe");
            }
            using (Process.Start(Profiles.Program, "--observe")) { }
        }
        internal static void Run()
        {
            bool first;
            using (var mutex = new Mutex(true, Agent, out first))
            {
                if (!first) return;
                var since = Process.GetCurrentProcess().StartTime.ToUniversalTime();
                var sessions = new Dictionary<string, Process>();
                while (true)
                {
                    var watch = Profiles.Read().Apps.Where(p => p.Watch && p.CanWatch).ToList();
                    if (watch.Count == 0) return;
                    foreach (var id in sessions.Keys.Where(id => !watch.Any(p => p.Id == id)).ToArray()) {
                        sessions[id].Dispose();
                        sessions.Remove(id);
                    }
                    foreach (var p in watch)
                    {
                        try
                        {
                            Process previous;
                            if (sessions.TryGetValue(p.Id, out previous)) {
                                if (!previous.HasExited) continue;
                                previous.Dispose();
                                sessions.Remove(p.Id);
                            }
                            IntPtr h = new Target(p).FindWindow();
                            if (h == IntPtr.Zero) continue;
                            int pid; Native.GetWindowThreadProcessId(h, out pid);
                            var owner = Process.GetProcessById(pid);
                            sessions[p.Id] = owner;
                            DateTime born = owner.StartTime.ToUniversalTime();
                            if (born < since || born.Ticks < p.WatchFromUtc) continue;
                            if (WasManual(p, born)) continue;
                            if (File.Exists(p.MoviePath)) using (Process.Start(Profiles.Program, "--handoff " + p.Id + " " + pid)) { }
                        }
                        catch (ArgumentException) { }
                        catch (InvalidOperationException) { }
                        catch (System.ComponentModel.Win32Exception) { }
                    }
                    Thread.Sleep(700);
                }
            }
        }
    }
}
