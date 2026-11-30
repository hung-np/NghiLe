using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Diagnostics;
using System.Windows.Automation;
using System.Windows.Input;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace NghiLe
{
    internal sealed class Playlist : IDisposable
    {
        private static readonly HashSet<string> Extensions =
            new HashSet<string>(new[] { ".mp3", ".wav", ".m4a" }, StringComparer.OrdinalIgnoreCase);
        private static readonly StringComparer Order = StringComparer.OrdinalIgnoreCase;
        private readonly string folder;
        private readonly HashSet<string> skipped = new HashSet<string>(Order);
        private double volume;
        private bool shuffle;
        private bool repeatOne;
        private readonly Random random = new Random();
        private readonly Stack<string> history = new Stack<string>();
        private MediaPlayer player;

        internal string Folder { get { return folder; } }
        internal string[] Tracks { get; private set; }
        internal string Selected { get; private set; }
        internal string Current { get; private set; }
        internal string Error { get; private set; }
        internal bool Playing { get; private set; }
        internal bool Opened { get; private set; }
        internal string PlaybackDiagnostic { get; private set; }
        internal event Action Changed;
        internal event Action PreferencesChanged;

        internal double Volume
        {
            get { return volume; }
            set
            {
                volume = double.IsNaN(value) || double.IsInfinity(value) ? .6 : Math.Max(0, Math.Min(1, value));
                if (player != null) player.Volume = volume;
                PreferencesUpdated();
            }
        }
        internal bool Shuffle
        {
            get { return shuffle; }
            set { shuffle = value; PreferencesUpdated(); }
        }
        internal bool RepeatOne
        {
            get { return repeatOne; }
            set { repeatOne = value; PreferencesUpdated(); }
        }
        internal double Duration
        {
            get { return Opened && player != null && player.NaturalDuration.HasTimeSpan ? player.NaturalDuration.TimeSpan.TotalSeconds : 0; }
        }
        internal double Position { get { return Opened && player != null ? player.Position.TotalSeconds : 0; } }

        private void PreferencesUpdated()
        {
            Notify();
            if (PreferencesChanged != null) PreferencesChanged();
        }

        internal void ApplyPreferences(double value, bool nextShuffle, bool nextRepeatOne)
        {
            shuffle = nextShuffle;
            repeatOne = nextRepeatOne;
            Volume = value;
        }

        internal void Seek(double seconds)
        {
            if (player != null && Opened && Duration > 0 && !double.IsNaN(seconds) && !double.IsInfinity(seconds))
                player.Position = TimeSpan.FromSeconds(Math.Max(0, Math.Min(Duration, seconds)));
        }

        internal void PlaySelection()
        {
            if (Selected != null) { skipped.Clear(); Start(Selected); }
            else if (!Playing) Toggle();
        }

        internal void Stop()
        {
            Selected = Current ?? Selected;
            ClosePlayer();
            Current = null;
            Playing = false;
            Notify();
        }

        internal void Move(bool previous)
        {
            Rescan();
            skipped.Clear();
            if (Tracks.Length == 0) { Stop(); return; }
            string path = null;
            if (previous)
            {
                while (history.Count > 0 && path == null)
                {
                    var candidate = history.Pop();
                    if (Tracks.Contains(candidate, Order)) path = candidate;
                }
                if (path == null)
                {
                    int index = Array.FindIndex(Tracks, item => Order.Equals(item, Current ?? Selected));
                    path = Tracks[(index > 0 ? index : Tracks.Length) - 1];
                }
            }
            else path = ChooseNext(Current ?? Selected);
            Start(path, !previous);
        }

        private string ChooseNext(string current)
        {
            if (!Shuffle) return Following(Tracks, current, skipped);
            var candidates = Tracks.Where(path => !skipped.Contains(path) && !Order.Equals(path, current)).ToArray();
            if (candidates.Length > 0) return candidates[random.Next(candidates.Length)];
            return Tracks.FirstOrDefault(path => !skipped.Contains(path));
        }

        internal Playlist(string folder, double volume = .6)
        {
            this.folder = folder;
            this.volume = double.IsNaN(volume) || double.IsInfinity(volume) ? .6 : Math.Max(0, Math.Min(1, volume));
            Tracks = new string[0];
        }

        internal static string[] Read(string folder)
        {
            try
            {
                return Directory.EnumerateFiles(folder)
                    .Where(path => Extensions.Contains(Path.GetExtension(path)))
                    .OrderBy(path => path, Order)
                    .ToArray();
            }
            catch (DirectoryNotFoundException) { return new string[0]; }
        }

        internal static string Following(string[] tracks, string current, HashSet<string> skipped)
        {
            return tracks.FirstOrDefault(path => Order.Compare(path, current) > 0 && !skipped.Contains(path))
                ?? tracks.FirstOrDefault(path => !skipped.Contains(path));
        }

        internal void Rescan()
        {
            try
            {
                var tracks = Read(folder);
                if (Tracks.SequenceEqual(tracks, Order)) return;
                Tracks = tracks;
                if (Selected != null && !Tracks.Contains(Selected, Order)) Selected = null;
                Notify();
            }
            catch (IOException) { Report("Không đọc được thư mục nhac."); }
            catch (UnauthorizedAccessException) { Report("Không có quyền đọc thư mục nhac."); }
        }

        internal void Select(string path)
        {
            if (!Tracks.Contains(path, Order) || Order.Equals(path, Selected ?? Current)) return;
            ClosePlayer();
            Selected = path;
            Current = null;
            Playing = false;
            Report(null);
        }

        internal void Toggle()
        {
            if (player == null)
            {
                Rescan();
                var path = Selected ?? Tracks.FirstOrDefault();
                if (path != null && Tracks.Contains(path, Order))
                {
                    skipped.Clear();
                    Start(path);
                }
                return;
            }

            if (Playing) player.Pause(); else player.Play();
            Playing = !Playing;
            Notify();
        }

        private void Start(string path, bool remember = true)
        {
            if (path == null) return;
            if (remember && Current != null && !Order.Equals(Current, path))
            {
                if (history.Count >= 1000) history.Clear();
                history.Push(Current);
            }
            ClosePlayer();
            Selected = null;
            Current = path;
            Error = null;
            Playing = true;
            var next = new MediaPlayer { Volume = volume };
            player = next;
            next.MediaOpened += PlayerOpened;
            next.MediaEnded += PlayerEnded;
            next.MediaFailed += PlayerFailed;
            try
            {
                next.Open(new Uri(path, UriKind.Absolute));
                next.Play();
                Notify();
            }
            catch (IOException error) { PlaybackDiagnostic = error.ToString(); Advance(true); }
            catch (InvalidOperationException error) { PlaybackDiagnostic = error.ToString(); Advance(true); }
            catch (NotSupportedException error) { PlaybackDiagnostic = error.ToString(); Advance(true); }
        }

        private void PlayerOpened(object sender, EventArgs args)
        {
            if (sender != player) return;
            Opened = true;
            Notify();
        }

        private void PlayerEnded(object sender, EventArgs args)
        {
            if (sender == player) Advance(false);
        }

        private void PlayerFailed(object sender, ExceptionEventArgs args)
        {
            if (sender != player) return;
            PlaybackDiagnostic = args.ErrorException == null ? "MediaFailed" : args.ErrorException.ToString();
            Advance(true);
        }

        private void Advance(bool failed)
        {
            if (!Playing)
            {
                if (failed) { Stop(); Report("Không phát được tệp nhạc."); }
                return;
            }
            var previous = Current;
            var completed = player;
            if (failed) skipped.Add(previous); else skipped.Clear();
            Rescan();
            if (!Playing || completed != player) return;
            var next = !failed && RepeatOne && Tracks.Contains(previous, Order) ? previous : ChooseNext(previous);
            if (next != null)
            {
                Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
                {
                    if (Playing && completed == player) Start(next);
                }));
                return;
            }
            ClosePlayer();
            Current = null;
            Playing = false;
            Report(failed ? "Không phát được tệp nhạc." : null);
        }

        private void Report(string message)
        {
            Error = message;
            Notify();
        }

        private void Notify() { if (Changed != null) Changed(); }

        private void ClosePlayer()
        {
            var previous = player;
            player = null;
            Opened = false;
            if (previous == null) return;
            previous.MediaOpened -= PlayerOpened;
            previous.MediaEnded -= PlayerEnded;
            previous.MediaFailed -= PlayerFailed;
            previous.Close();
        }

        public void Dispose() { ClosePlayer(); }
    }

    internal sealed class MusicView : PanelPage, IDisposable
    {
        private sealed class TrackItem
        {
            public string Path { get; private set; }
            public string Title { get; private set; }

            internal TrackItem(string path)
            {
                Path = path;
                Title = System.IO.Path.GetFileNameWithoutExtension(path);
            }
        }

        private readonly Playlist playlist;
        private readonly ListBox songs;
        private readonly Button toggle;
        private readonly TextBlock status;
        private readonly TextBlock elapsed;
        private readonly TextBlock volumeLabel;
        private readonly Slider position;
        private readonly Slider volumeSlider;
        private readonly CheckBox shuffle;
        private readonly CheckBox repeatOne;
        private readonly Button previous;
        private readonly Button next;
        private readonly Button stop;
        private readonly DispatcherTimer progress;
        private bool dragging;
        private static readonly TimeSpan ChangeDelay = TimeSpan.FromMilliseconds(120);
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);
        private readonly DispatcherTimer refresh;
        private FileSystemWatcher parentWatcher;
        private FileSystemWatcher trackWatcher;
        private int refreshQueued;
        private int restartWatchers;
        private bool disposed;
        private string[] displayed;
        private bool rendering;

        internal MusicView(Playlist playlist, ResourceDictionary theme) : base("Danh sách nhạc", theme)
        {
            this.playlist = playlist;
            songs = new ListBox { FontSize = 14, Background = (Brush)FindResource("PanelField"),
                BorderBrush = (Brush)FindResource("PanelLine"), BorderThickness = new Thickness(1),
                Foreground = (Brush)FindResource("PanelInk"), Padding = new Thickness(2),
                ItemTemplate = (DataTemplate)FindResource("PanelTrackItem") };
            ScrollViewer.SetHorizontalScrollBarVisibility(songs, ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(songs, ScrollBarVisibility.Auto);
            ScrollViewer.SetCanContentScroll(songs, true);
            VirtualizingPanel.SetVirtualizationMode(songs, VirtualizationMode.Recycling);
            System.Windows.Automation.AutomationProperties.SetName(songs, "Danh sách nhạc");
            songs.SelectionChanged += (s, e) =>
            {
                if (!rendering && songs.SelectedItem is TrackItem)
                    playlist.Select(((TrackItem)songs.SelectedItem).Path);
            };
            songs.MouseDoubleClick += (s, e) =>
            {
                if (ItemsControl.ContainerFromElement(songs, e.OriginalSource as DependencyObject) is ListBoxItem)
                    playlist.PlaySelection();
            };
            songs.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { playlist.PlaySelection(); e.Handled = true; }
            };
            toggle = new Button { Content = "Bắt đầu phát", Style = (Style)FindResource("PanelPrimary"),
                FontSize = 14, MinHeight = 34, MinWidth = 130, HorizontalAlignment = HorizontalAlignment.Left };
            toggle.Click += (s, e) => playlist.Toggle();
            status = new TextBlock { Foreground = (Brush)FindResource("PanelMuted"), FontSize = 13,
                TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 5) };
            var footer = new StackPanel();
            footer.Children.Add(status);
            var transport = new WrapPanel();
            previous = ControlButton("Bài trước", "MusicPrevious", () => playlist.Move(true));
            next = ControlButton("Bài sau", "MusicNext", () => playlist.Move(false));
            stop = ControlButton("Dừng", "MusicStop", () => playlist.Stop());
            toggle.Name = "MusicToggle";
            toggle.Margin = new Thickness(0, 0, 6, 6);
            transport.Children.Add(previous);
            transport.Children.Add(toggle);
            transport.Children.Add(next);
            transport.Children.Add(stop);

            position = new Slider { Name = "MusicPosition", Minimum = 0, Maximum = 1,
                SmallChange = 5, LargeChange = 15, Margin = new Thickness(0, 4, 0, 4) };
            AutomationProperties.SetName(position, "Vị trí phát, giây");
            position.AddHandler(System.Windows.Controls.Primitives.Thumb.DragStartedEvent,
                new System.Windows.Controls.Primitives.DragStartedEventHandler((s, e) => dragging = true));
            position.AddHandler(System.Windows.Controls.Primitives.Thumb.DragCompletedEvent,
                new System.Windows.Controls.Primitives.DragCompletedEventHandler((s, e) =>
                {
                    dragging = false;
                    playlist.Seek(position.Value);
                }));
            position.ValueChanged += (s, e) =>
            {
                if (!rendering)
                {
                    if (!dragging) playlist.Seek(position.Value);
                    elapsed.Text = TimeLabel(position.Value) + " / " + TimeLabel(playlist.Duration);
                }
            };
            elapsed = new TextBlock { Foreground = (Brush)FindResource("PanelMuted"), FontSize = 12 };
            footer.Children.Add(position);
            footer.Children.Add(elapsed);
            footer.Children.Add(transport);

            shuffle = new CheckBox { Name = "MusicShuffle", Content = "Ngẫu nhiên", IsChecked = playlist.Shuffle,
                Margin = new Thickness(0, 4, 16, 4), VerticalAlignment = VerticalAlignment.Center };
            repeatOne = new CheckBox { Name = "MusicRepeatOne", Content = "Lặp một bài", IsChecked = playlist.RepeatOne,
                Margin = new Thickness(0, 4, 0, 4), VerticalAlignment = VerticalAlignment.Center };
            shuffle.Checked += (s, e) => { if (!rendering) playlist.Shuffle = true; };
            shuffle.Unchecked += (s, e) => { if (!rendering) playlist.Shuffle = false; };
            repeatOne.Checked += (s, e) => { if (!rendering) playlist.RepeatOne = true; };
            repeatOne.Unchecked += (s, e) => { if (!rendering) playlist.RepeatOne = false; };
            var modes = new WrapPanel();
            modes.Children.Add(shuffle);
            modes.Children.Add(repeatOne);
            footer.Children.Add(modes);

            var volumeRow = new DockPanel { Margin = new Thickness(0, 6, 0, 4) };
            volumeLabel = new TextBlock { Width = 110, VerticalAlignment = VerticalAlignment.Center,
                Foreground = (Brush)FindResource("PanelMuted"), FontSize = 13 };
            volumeRow.Children.Add(volumeLabel);
            volumeSlider = new Slider { Name = "MusicVolume", Minimum = 0, Maximum = 100,
                Value = playlist.Volume * 100, SmallChange = 1, LargeChange = 10 };
            AutomationProperties.SetName(volumeSlider, "Âm lượng phần trăm");
            volumeSlider.ValueChanged += (s, e) => { if (!rendering) playlist.Volume = volumeSlider.Value / 100; };
            volumeRow.Children.Add(volumeSlider);
            footer.Children.Add(volumeRow);
            var files = new WrapPanel();
            files.Children.Add(ControlButton("Thêm nhạc…", "MusicAddFiles", ImportTracks));
            files.Children.Add(ControlButton("Mở thư mục nhạc", "MusicOpenFolder", OpenFolder));
            footer.Children.Add(files);
            SetContent(songs, footer);
            progress = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(500) };
            progress.Tick += (s, e) => UpdateProgress();

            refresh = new DispatcherTimer(DispatcherPriority.Background);
            refresh.Tick += (s, e) => RefreshTracks();
            IsVisibleChanged += (s, e) =>
            {
                if (disposed) return;
                if (IsVisible)
                {
                    Interlocked.Exchange(ref restartWatchers, 1);
                    RefreshTracks();
                    progress.Start();
                    UpdateProgress();
                }
                else { StopWatching(); progress.Stop(); }
            };
            playlist.Changed += Render;
            Render();
        }

        private Button ControlButton(string caption, string controlName, Action action)
        {
            var button = new Button { Name = controlName, Content = caption, FontSize = 13,
                MinHeight = 34, Margin = new Thickness(0, 0, 6, 6) };
            button.Click += (s, e) => action();
            return button;
        }

        private static string TimeLabel(double seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
        }

        private void UpdateProgress()
        {
            rendering = true;
            try
            {
                position.IsEnabled = playlist.Duration > 0;
                position.Maximum = Math.Max(1, playlist.Duration);
                if (!dragging) position.Value = Math.Min(position.Maximum, playlist.Position);
                elapsed.Text = TimeLabel(position.Value) + " / " + TimeLabel(playlist.Duration);
            }
            finally { rendering = false; }
        }

        private void OpenFolder()
        {
            try
            {
                Directory.CreateDirectory(playlist.Folder);
                Process.Start(new ProcessStartInfo(playlist.Folder) { UseShellExecute = true });
            }
            catch (Exception error)
            {
                if (!(error is IOException || error is UnauthorizedAccessException || error is Win32Exception)) throw;
                status.Text = "Không mở được thư mục nhạc. " + error.Message;
            }
        }

        private void ImportTracks()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Thêm nhạc vào Nghỉ Lễ",
                Filter = "Tệp âm thanh|*.mp3;*.wav;*.m4a", Multiselect = true };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            int added = 0, existing = 0, failed = 0;
            foreach (var source in dialog.FileNames)
            {
                string staging = null;
                try
                {
                    Directory.CreateDirectory(playlist.Folder);
                    var destination = Path.Combine(playlist.Folder, Path.GetFileName(source));
                    if (File.Exists(destination)) { existing++; continue; }
                    staging = Path.Combine(playlist.Folder, ".import-" + Guid.NewGuid().ToString("N") + ".tmp");
                    File.Copy(source, staging, false);
                    File.Move(staging, destination);
                    added++;
                }
                catch (IOException) { failed++; }
                catch (UnauthorizedAccessException) { failed++; }
                finally
                {
                    if (staging != null)
                    {
                        try { File.Delete(staging); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }
            }
            playlist.Rescan();
            status.Text = "Đã thêm " + added + " bài" + (existing > 0 ? " · " + existing + " tệp đã có cùng tên" : "") +
                (failed > 0 ? " · " + failed + " tệp không sao chép được" : "") + ".";
        }

        private void RefreshTracks()
        {
            refresh.Stop();
            Interlocked.Exchange(ref refreshQueued, 0);
            if (!IsVisible || disposed) return;

            if (Interlocked.Exchange(ref restartWatchers, 0) != 0)
            {
                ReleaseWatchers();
                try
                {
                    // The parent watch detects recreation and moves of nhac itself.
                    parentWatcher = Watch(Path.GetDirectoryName(playlist.Folder), Path.GetFileName(playlist.Folder),
                        NotifyFilters.DirectoryName, true);
                    if (Directory.Exists(playlist.Folder))
                        trackWatcher = Watch(playlist.Folder, "*", NotifyFilters.FileName, false);
                }
                catch (IOException) { RetryWatching(); }
                catch (UnauthorizedAccessException) { RetryWatching(); }
                catch (ArgumentException) { RetryWatching(); }
                catch (Win32Exception) { RetryWatching(); }
            }
            playlist.Rescan();
        }

        private FileSystemWatcher Watch(string folder, string filter, NotifyFilters changes, bool restart)
        {
            var watcher = new FileSystemWatcher(folder, filter) { NotifyFilter = changes };
            FileSystemEventHandler changed = (s, e) => QueueRefresh(restart);
            watcher.Created += changed;
            watcher.Deleted += changed;
            watcher.Renamed += (s, e) => QueueRefresh(restart);
            watcher.Error += (s, e) => QueueRefresh(true);
            try
            {
                watcher.EnableRaisingEvents = true;
                return watcher;
            }
            catch
            {
                watcher.Dispose();
                throw;
            }
        }

        private void QueueRefresh(bool restart)
        {
            if (restart) Interlocked.Exchange(ref restartWatchers, 1);
            if (Interlocked.Exchange(ref refreshQueued, 1) != 0) return;

            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (!IsVisible || disposed) return;
                refresh.Stop();
                refresh.Interval = ChangeDelay;
                refresh.Start();
            }));
        }

        private void RetryWatching()
        {
            ReleaseWatchers();
            Interlocked.Exchange(ref restartWatchers, 1);
            refresh.Interval = RetryDelay;
            refresh.Start();
        }

        private void ReleaseWatchers()
        {
            if (trackWatcher != null) trackWatcher.Dispose();
            if (parentWatcher != null) parentWatcher.Dispose();
            trackWatcher = null;
            parentWatcher = null;
        }

        private void StopWatching()
        {
            refresh.Stop();
            ReleaseWatchers();
        }

        private void Render()
        {
            rendering = true;
            try
            {
                if (!ReferenceEquals(displayed, playlist.Tracks))
                {
                    displayed = playlist.Tracks;
                    songs.ItemsSource = displayed.Select(path => new TrackItem(path)).ToArray();
                }
                var highlighted = playlist.Selected ?? playlist.Current;
                var selected = Array.FindIndex(displayed, path => StringComparer.OrdinalIgnoreCase.Equals(path, highlighted));
                if (songs.SelectedIndex != selected)
                {
                    songs.SelectedIndex = selected;
                    if (selected >= 0) songs.ScrollIntoView(songs.SelectedItem);
                }
                toggle.Content = playlist.Playing ? "Tạm dừng" : playlist.Current != null ? "Tiếp tục" : "Bắt đầu phát";
                toggle.IsEnabled = displayed.Length > 0 || playlist.Current != null;
                status.Text = playlist.Error ?? (playlist.Current != null
                    ? (playlist.Playing ? "Đang phát: " : "Tạm dừng: ") + Path.GetFileNameWithoutExtension(playlist.Current)
                    : playlist.Selected != null ? "Đã chọn: " + Path.GetFileNameWithoutExtension(playlist.Selected)
                    : displayed.Length == 0 ? "Thêm nhạc vào thư mục nhac." : displayed.Length + " bài trong thư mục");
                status.ToolTip = status.Text;
                previous.IsEnabled = next.IsEnabled = displayed.Length > 0;
                stop.IsEnabled = playlist.Current != null;
                shuffle.IsChecked = playlist.Shuffle;
                repeatOne.IsChecked = playlist.RepeatOne;
                volumeSlider.Value = playlist.Volume * 100;
                volumeLabel.Text = "Âm lượng " + Math.Round(playlist.Volume * 100) + "%";
            }
            finally { rendering = false; }
            UpdateProgress();
        }

        public void Dispose()
        {
            disposed = true;
            progress.Stop();
            StopWatching();
            playlist.Changed -= Render;
        }
    }
}
