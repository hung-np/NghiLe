using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace NghiLe
{
    internal static class MusicChecks
    {
        internal static int Run()
        {
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "NghiLe-music-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var first = Path.Combine(folder, "01.wav");
            var second = Path.Combine(folder, "02.WAV");
            var added = Path.Combine(folder, "03.wav");
            var ignored = Path.Combine(folder, "not-a-track.txt");
            try
            {
                WriteWave(first);
                WriteWave(second);
                File.WriteAllText(ignored, "ignore");
                using (var playlist = new Playlist(folder, 0))
                {
                    playlist.Rescan();
                    if (!playlist.Tracks.SequenceEqual(new[] { first, second })) return 40;
                    var skipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (Playlist.Following(playlist.Tracks, second, skipped) != first) return 41;
                    skipped.Add(first);
                    if (Playlist.Following(playlist.Tracks, second, skipped) != second) return 42;

                    var played = new List<string>();
                    var frame = new DispatcherFrame();
                    playlist.Changed += () =>
                    {
                        if (playlist.Error != null) { Console.Error.WriteLine(playlist.PlaybackDiagnostic ?? playlist.Error); frame.Continue = false; return; }
                        if (!playlist.Opened) return;
                        var path = playlist.Current;
                        if (played.Count > 0 && played[played.Count - 1] == path) return;
                        played.Add(path);
                        if (played.Count == 1) WriteWave(added);
                        if (played.Count == 4) frame.Continue = false;
                    };
                    if (!SelectAndPlay(playlist, second)) return 46;
                    WaitFor(frame);
                    Console.Error.WriteLine("Opened: " + string.Join(", ", played.Select(Path.GetFileName)));
                    if (!played.SequenceEqual(new[] { second, added, first, second })) return 43;
                }
                int controls = CheckPlaybackControls(folder);
                return controls == 0 ? CheckFolderChanges(folder) : controls;
            }
            finally
            {
                foreach (var path in new[] { first, second, added, ignored }) File.Delete(path);
                Directory.Delete(folder);
            }
        }

        private static int CheckPlaybackControls(string folder)
        {
            using (var playlist = new Playlist(folder, 0))
            {
                playlist.Rescan();
                var first = playlist.Tracks[0];
                var second = playlist.Tracks[1];
                playlist.Select(first);
                playlist.PlaySelection();
                if (!WaitUntil(() => playlist.Opened && playlist.Current == first)) return 172;
                playlist.Toggle();
                playlist.Seek(.2);
                if (playlist.Playing || playlist.Duration < .4 || Math.Abs(playlist.Position - .2) > .1) return 173;
                playlist.Move(false);
                if (!WaitUntil(() => playlist.Opened && playlist.Current == second)) return 174;
                playlist.Move(true);
                if (!WaitUntil(() => playlist.Opened && playlist.Current == first)) return 175;
                playlist.RepeatOne = true;
                int replays = 0;
                bool wasOpen = playlist.Opened;
                playlist.Changed += () =>
                {
                    if (playlist.Opened && !wasOpen && playlist.Current == first) replays++;
                    wasOpen = playlist.Opened;
                };
                if (!WaitUntil(() => replays > 0)) return 176;
                playlist.RepeatOne = false;
                playlist.Shuffle = true;
                playlist.Move(false);
                if (!WaitUntil(() => playlist.Opened && playlist.Current != first)) return 177;
                playlist.Toggle();
                playlist.Volume = 1.5;
                if (playlist.Volume != 1) return 178;
                playlist.Volume = -1;
                if (playlist.Volume != 0) return 179;
                playlist.Stop();
                if (playlist.Current != null || playlist.Playing || playlist.Opened) return 180;
                playlist.ApplyPreferences(.25, false, true);
                if (playlist.Volume != .25 || playlist.Shuffle || !playlist.RepeatOne) return 181;
            }
            return 0;
        }

        private static bool WaitUntil(Func<bool> condition)
        {
            if (condition()) return true;
            var frame = new DispatcherFrame();
            var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
            poll.Tick += (s, e) => { if (condition()) frame.Continue = false; };
            poll.Start();
            try { WaitFor(frame); }
            finally { poll.Stop(); }
            return condition();
        }

        private static int CheckFolderChanges(string root)
        {
            var folder = Path.Combine(root, "watch");
            var moved = Path.Combine(root, "moved");
            var track = Path.Combine(folder, "new.wav");
            var renamed = Path.Combine(folder, "renamed.wav");
            using (var playlist = new Playlist(folder))
            using (var view = new MusicView(playlist, PanelPage.LoadTheme()))
            {
                var window = new Window { Content = view, Width = 220, Height = 180, ShowInTaskbar = false, ShowActivated = false };
                window.Show();
                try
                {
                    Directory.CreateDirectory(folder);
                    WriteWave(track);
                    if (!WaitForTracks(playlist, track)) return 140;
                    File.Move(track, renamed);
                    if (!WaitForTracks(playlist, renamed)) return 141;
                    Directory.Move(folder, moved);
                    if (!WaitForTracks(playlist)) return 142;
                    Directory.CreateDirectory(folder);
                    WriteWave(track);
                    if (!WaitForTracks(playlist, track)) return 143;
                    File.Delete(track);
                    return WaitForTracks(playlist) ? 0 : 144;
                }
                finally
                {
                    window.Close();
                    view.Dispose();
                    foreach (var directory in new[] { folder, moved })
                    {
                        if (!Directory.Exists(directory)) continue;
                        File.Delete(Path.Combine(directory, "new.wav"));
                        File.Delete(Path.Combine(directory, "renamed.wav"));
                        Directory.Delete(directory);
                    }
                }
            }
        }

        private static bool WaitForTracks(Playlist playlist, params string[] paths)
        {
            if (playlist.Tracks.SequenceEqual(paths)) return true;
            var frame = new DispatcherFrame();
            Action onChanged = () => { if (playlist.Tracks.SequenceEqual(paths)) frame.Continue = false; };
            playlist.Changed += onChanged;
            try { WaitFor(frame); }
            finally { playlist.Changed -= onChanged; }
            return playlist.Tracks.SequenceEqual(paths);
        }

        internal static int VerifyFolder(string folder)
        {
            using (var playlist = new Playlist(folder, 0))
            {
                playlist.Rescan();
                var tracks = playlist.Tracks;
                if (tracks.Length == 0) return 44;
                var frame = new DispatcherFrame();
                var opened = 0;
                playlist.Changed += () =>
                {
                    if (playlist.Error != null) { frame.Continue = false; return; }
                    if (!playlist.Opened || opened == tracks.Length) return;
                    if (playlist.Current != tracks[opened]) { frame.Continue = false; return; }
                    opened++;
                    if (opened == tracks.Length) frame.Continue = false;
                    else Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Normal,
                        new Action(() => { if (!SelectAndPlay(playlist, tracks[opened])) frame.Continue = false; }));
                };
                if (!SelectAndPlay(playlist, tracks[0])) return 46;
                WaitFor(frame);
                Console.Error.WriteLine("Verified audio files: " + opened + "/" + tracks.Length);
                return opened == tracks.Length ? 0 : 45;
            }
        }

        private static bool SelectAndPlay(Playlist playlist, string path)
        {
            playlist.Select(path);
            playlist.Rescan();
            if (playlist.Selected != path || playlist.Current != null || playlist.Playing || playlist.Opened) return false;
            playlist.Toggle();
            return playlist.Current == path && playlist.Playing;
        }

        private static void WaitFor(DispatcherFrame frame)
        {
            var timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
            timeout.Tick += (s, e) => frame.Continue = false;
            timeout.Start();
            Dispatcher.PushFrame(frame);
            timeout.Stop();
        }

        private static void WriteWave(string path)
        {
            const int rate = 16000;
            const int bytes = rate; // 500 ms, 16-bit mono.
            using (var file = new BinaryWriter(File.Create(path)))
            {
                file.Write(Encoding.ASCII.GetBytes("RIFF"));
                file.Write(36 + bytes);
                file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                file.Write(16);
                file.Write((short)1);
                file.Write((short)1);
                file.Write(rate);
                file.Write(rate * 2);
                file.Write((short)2);
                file.Write((short)16);
                file.Write(Encoding.ASCII.GetBytes("data"));
                file.Write(bytes);
                file.Write(new byte[bytes]);
            }
        }
    }
}
