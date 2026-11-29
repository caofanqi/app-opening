using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace AppOpening
{
    internal partial class Launcher
    {
        readonly Profiles profiles = Profiles.Read();
        readonly ListBox apps = new ListBox();
        readonly ComboBox movies = new ComboBox();
        readonly CheckBox watch = new CheckBox();
        readonly TextBlock heading = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold };
        readonly StackPanel editor = new StackPanel();
        Profile current;
        string draft;
        bool updating;

        internal Launcher()
        {
            Title = "开场秀 · App Opening"; Width = 750; Height = 435;
            MinWidth = 630; MinHeight = 395; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var root = new DockPanel { Margin = new Thickness(20) };
            var side = new DockPanel { Width = 235, Margin = new Thickness(0, 0, 24, 0) };
            var tools = new StackPanel { Orientation = Orientation.Horizontal };
            tools.Children.Add(ButtonFor("添加应用…", AddApp)); tools.Children.Add(ButtonFor("移除配置", RemoveApp));
            var restore = ButtonFor("恢复内置应用", delegate
            {
                if (!AllowLeave()) return;
                profiles.Discover(true); profiles.Write(); Refresh(current);
            });
            DockPanel.SetDock(restore, Dock.Bottom); side.Children.Add(restore);
            DockPanel.SetDock(tools, Dock.Bottom); side.Children.Add(tools); side.Children.Add(apps);
            DockPanel.SetDock(side, Dock.Left); root.Children.Add(side); root.Children.Add(editor); Content = root;
            editor.Children.Add(heading);
            editor.Children.Add(new Label { Content = "启动动画", Margin = new Thickness(0, 15, 0, 0) });
            var movieRow = new DockPanel();
            var preview = ButtonFor("预览动画", delegate { PreviewMovie(MoviePath()); }); DockPanel.SetDock(preview, Dock.Right);
            movieRow.Children.Add(preview); movieRow.Children.Add(movies); editor.Children.Add(movieRow);
            watch.Margin = new Thickness(0, 16, 0, 12); editor.Children.Add(watch);
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            actions.Children.Add(ButtonFor("保存", delegate { Save(); })); actions.Children.Add(ButtonFor("启动", Launch));
            actions.Children.Add(ButtonFor("创建桌面启动图标", CreateDesktopShortcut));
            editor.Children.Add(actions);
            editor.Children.Add(new TextBlock { Text = "用创建的桌面图标启动，应用会在动画播放期间打开。", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 4, 4, 0) });
            editor.Children.Add(CreatorButton());
            apps.SelectionChanged += delegate
            {
                if (updating) return;
                var next = apps.SelectedItem as ListBoxItem;
                if (next == null) return;
                if (!AllowLeave()) { updating = true; apps.SelectedItem = apps.Items.Cast<ListBoxItem>().First(x => x.Tag == current); updating = false; return; }
                Refresh((Profile)next.Tag);
            };
            movies.SelectionChanged += delegate
            {
                if (updating || current == null) return;
                int i = movies.SelectedIndex;
                if (i >= 0 && i < Files.Length) draft = Files[i];
                else if (i == movies.Items.Count - 1)
                {
                    var choose = new OpenFileDialog { Filter = "MP4 视频|*.mp4" };
                    if (choose.ShowDialog(this) == true) draft = choose.FileName;
                    FillMovies();
                }
            };
            Closing += delegate (object sender, CancelEventArgs e) { if (!AllowLeave()) e.Cancel = true; };
            Loaded += delegate
            {
                profiles.Discover();
                if (!profiles.Imported) ImportOld();
                profiles.Write(); Refresh(null);
            };
        }
        Button ButtonFor(string label, Action action)
        {
            var button = new Button { Content = label, Padding = new Thickness(12, 5, 12, 5), Margin = new Thickness(2) };
            button.Click += delegate { try { action(); } catch (Exception ex) { MessageBox.Show(this, ex.Message, Title); } };
            return button;
        }
        void ImportOld()
        {
            using (var old = Registry.CurrentUser.OpenSubKey(@"Software\Antigravity Boot"))
            {
                if (old != null && MessageBox.Show(this, "导入旧版 Gemini 和 Antigravity 的动画选择？", "开场秀", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    foreach (var p in profiles.Apps)
                    {
                        var k = p.Web ? "Gemini" : p.Name;
                        if (k != "Gemini" && k != "Antigravity") continue;
                        object index = old.GetValue(k);
                        if (index is int && (int)index >= 0 && (int)index < 5) p.Movie = Files[(int)index];
                    }
                }
            }
            profiles.Imported = true;
        }
        void Refresh(Profile select)
        {
            updating = true; apps.Items.Clear();
            foreach (var p in profiles.Apps.OrderBy(x => x.Name))
            {
                var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(4) };
                var icon = Native.IconFor(p);
                if (icon != null) panel.Children.Add(new Image { Width = 28, Height = 28, Margin = new Thickness(0, 0, 8, 0), Source = icon });
                panel.Children.Add(new TextBlock { Text = p.Name + "\n" + (p.Watch ? "监听已开启" : "手动启动") });
                var item = new ListBoxItem { Content = panel, Tag = p }; apps.Items.Add(item);
                if (p == select) apps.SelectedItem = item;
            }
            if (apps.SelectedItem == null && apps.Items.Count > 0) apps.SelectedIndex = 0;
            updating = false; LoadProfile(apps.SelectedItem == null ? null : (Profile)((ListBoxItem)apps.SelectedItem).Tag);
        }
        void LoadProfile(Profile p)
        {
            current = p; editor.Visibility = p == null ? Visibility.Hidden : Visibility.Visible;
            if (p == null) return;
            heading.Text = p.Name; draft = p.Movie; FillMovies(); watch.IsEnabled = p.CanWatch;
            watch.Content = p.CanWatch ? "支持原图标触发 · 从原 App 冷启动时播放动画" : "仅手动启动";
            watch.IsChecked = p.Watch;
        }
        void FillMovies()
        {
            updating = true; movies.Items.Clear(); foreach (var name in Names) movies.Items.Add(name);
            int i = Array.IndexOf(Files, draft);
            if (i < 0) { i = movies.Items.Add(Path.GetFileName(draft)); }
            movies.Items.Add("选择本地 MP4…"); movies.SelectedIndex = i; updating = false;
        }
        string MoviePath()
        {
            var path = Path.IsPathRooted(draft) ? draft : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Media", "Presets", draft + ".mp4");
            if (!File.Exists(path)) throw new IOException("动画文件已移动，请重新选择。");
            return path;
        }
        bool AllowLeave()
        {
            if (current == null || (current.Movie == draft && current.Watch == (watch.IsChecked == true))) return true;
            var answer = MessageBox.Show(this, "保存当前应用的修改？", "开场秀", MessageBoxButton.YesNoCancel);
            if (answer != MessageBoxResult.Yes) return answer == MessageBoxResult.No;
            try { return Save(); } catch (Exception ex) { MessageBox.Show(this, ex.Message); return false; }
        }
        bool Save()
        {
            MoviePath();
            if (current.StoreId == null && !File.Exists(current.Exe)) throw new IOException("应用已移动，请移除旧配置并重新选择程序。");
            bool before = current.Watch; string prev = current.Movie;
            long previousStart = current.WatchFromUtc;
            current.Movie = draft; current.Watch = current.CanWatch && watch.IsChecked == true;
            if (current.Watch && !before) current.WatchFromUtc = DateTime.UtcNow.Ticks;
            try { profiles.Write(); Observer.Configure(profiles); }
            catch { current.Movie = prev; current.Watch = before; current.WatchFromUtc = previousStart; profiles.Write(); throw; }
            Refresh(current); return true;
        }
        void AddApp()
        {
            var picker = new OpenFileDialog { Filter = "应用程序或快捷方式|*.exe;*.lnk", DereferenceLinks = false };
            if (picker.ShowDialog(this) != true || !AllowLeave()) return;
            var chosen = Profiles.FromFile(picker.FileName);
            var p = profiles.Add(chosen);
            p.Arguments = chosen.Arguments; p.Directory = chosen.Directory; p.ManualOnly = chosen.ManualOnly;
            if (!p.CanWatch) p.Watch = false;
            profiles.Write(); Observer.Configure(profiles); Refresh(p);
        }
        void RemoveApp()
        {
            if (current == null) return;
            profiles.Removed.Add(current.Identity); profiles.Apps.Remove(current);
            profiles.Write(); Observer.Configure(profiles); Refresh(null);
        }
        void Launch()
        {
            if (!Save()) return;
            var target = new Target(current);
            var animation = new Playback(target, MoviePath());
            var manual = new Mutex(false, Observer.ManualLock(current));
            var started = DateTime.UtcNow;
            animation.Closed += delegate
            {
                try { Observer.RecordManualLaunch(current, started); } finally { manual.Dispose(); }
            };
            try { target.Launch(); animation.Show(); } catch { manual.Dispose(); throw; }
            Close();
        }
        void CreateDesktopShortcut()
        {
            if (!Save()) return;
            var file = current.CreateShortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            MessageBox.Show(this, "以后请双击桌面上的「" + Path.GetFileNameWithoutExtension(file) + "」。", "桌面启动图标已就绪");
        }
        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--intro")
            {
                try { StartFromShortcut(args[1]); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "开场秀"); }
                return;
            }
            if (args.Length == 1 && args[0] == "--observe") { Observer.Run(); return; }
            if (args.Length == 3 && args[0] == "--handoff")
            {
                int pid; var p = Profiles.Read().Apps.Find(x => x.Watch && x.Id == args[1]);
                if (p == null || !int.TryParse(args[2], out pid) || !File.Exists(p.MoviePath)) return;
                var target = new Target(p, pid);
                var window = target.FindWindow();
                if (window != IntPtr.Zero) new Application().Run(new Playback(target, p.MoviePath, window));
                return;
            }
            bool first;
            using (var guard = new Mutex(true, @"Local\Bozi.AppOpening.Manager", out first))
            {
                if (first) new Application().Run(new Launcher());
                else foreach (var other in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName)) using (other)
                            if (other.MainWindowTitle == "开场秀 · App Opening") Native.SetForegroundWindow(other.MainWindowHandle);
            }
        }

        static void StartFromShortcut(string identity)
        {
            var p = Profiles.Read().Apps.FirstOrDefault(app =>
                string.Equals(app.Identity, identity, StringComparison.OrdinalIgnoreCase));
            if (p == null) throw new IOException("请先在开场秀配置中心添加这个应用，或使用应用的原快捷方式。");
            var target = new Target(p);
            bool first;
            using (var guard = new Mutex(false, Observer.ManualLock(p), out first))
            {
                if (!first) return;
                bool trackWindow = p.CanWatch || p.Web;
                var existing = trackWindow ? target.FindWindow() : IntPtr.Zero;
                if (existing != IntPtr.Zero)
                {
                    if (Native.IsIconic(existing)) Native.ShowWindowAsync(existing, 9);
                    Native.SetForegroundWindow(existing);
                    return;
                }
                var started = DateTime.UtcNow;
                bool attempted = false;
                Action launchOnce = delegate
                {
                    if (attempted) return;
                    attempted = true;
                    target.Launch();
                };
                if (File.Exists(p.MoviePath))
                {
                    var playback = new Playback(target, p.MoviePath, waitForWindow: trackWindow);
                    Exception failure = null;
                    playback.ContentRendered += delegate
                    {
                        try { launchOnce(); }
                        catch (Exception ex) { failure = ex; playback.Close(); }
                    };
                    playback.ShowDialog();
                    if (failure != null) throw new IOException("启动应用失败：" + failure.Message, failure);
                }
                launchOnce(); // Also launch if the intro is skipped before its first render.
                if (p.Watch && p.CanWatch)
                {
                    var wait = Stopwatch.StartNew();
                    while (wait.Elapsed < TimeSpan.FromSeconds(30) && target.FindWindow() == IntPtr.Zero)
                        Thread.Sleep(150);
                    Observer.RecordManualLaunch(p, started);
                }
            }
        }
    }
}
