using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

namespace NghiLe
{
    public sealed class StopwatchSession
    {
        public long ElapsedTicks { get; set; }
        public long RunningSinceUtcTicks { get; set; }
        public long[] LapTicks { get; set; }
    }

    internal sealed class LapStopwatch
    {
        private readonly Func<long> monotonicTicks;
        private readonly Func<DateTime> utcNow;
        private readonly List<long> laps = new List<long>();
        private long elapsed;
        private long startedAt;
        internal bool Running { get; private set; }
        internal IReadOnlyList<long> Laps { get { return laps; } }
        internal long ElapsedTicks
        {
            get { return AddElapsed(elapsed, Running ? monotonicTicks() - startedAt : 0); }
        }
        internal long LastLapTicks { get { return laps.Count == 0 ? 0 : laps[laps.Count - 1]; } }
        internal event Action Changed;

        internal LapStopwatch(StopwatchSession session = null, Func<long> clock = null, Func<DateTime> wallClock = null)
        {
            if (clock == null)
            {
                var stopwatch = Stopwatch.StartNew();
                clock = () => stopwatch.Elapsed.Ticks;
            }
            monotonicTicks = clock;
            utcNow = wallClock ?? (() => DateTime.UtcNow);
            if (session == null) return;

            elapsed = Math.Max(0, session.ElapsedTicks);
            foreach (long mark in session.LapTicks ?? new long[0])
                if (mark > LastLapTicks && mark <= elapsed) laps.Add(mark);
            if (session.RunningSinceUtcTicks <= 0 || session.RunningSinceUtcTicks > DateTime.MaxValue.Ticks) return;

            elapsed = AddElapsed(elapsed, utcNow().Ticks - session.RunningSinceUtcTicks);
            startedAt = monotonicTicks();
            Running = true;
        }

        private static long AddElapsed(long value, long increment)
        {
            return value + Math.Min(Math.Max(0, increment), long.MaxValue - value);
        }

        internal StopwatchSession Snapshot()
        {
            return new StopwatchSession
            {
                ElapsedTicks = ElapsedTicks,
                RunningSinceUtcTicks = Running ? utcNow().Ticks : 0,
                LapTicks = laps.ToArray()
            };
        }

        internal void Toggle()
        {
            if (Running) elapsed = ElapsedTicks;
            else startedAt = monotonicTicks();
            Running = !Running;
            if (Changed != null) Changed();
        }

        internal void MarkLap()
        {
            if (!Running) return;
            long mark = ElapsedTicks;
            if (mark <= LastLapTicks) return;
            laps.Add(mark);
            if (Changed != null) Changed();
        }

        internal void Reset()
        {
            Running = false;
            elapsed = 0;
            laps.Clear();
            if (Changed != null) Changed();
        }

        internal static string Format(long ticks)
        {
            var time = TimeSpan.FromTicks(ticks);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}.{3:00}",
                time.Days * 24L + time.Hours, time.Minutes, time.Seconds, time.Milliseconds / 10);
        }

        internal static bool Check()
        {
            var now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            long ticks = 0;
            var watch = new LapStopwatch(clock: () => ticks, wallClock: () => now);
            watch.Toggle();
            ticks = TimeSpan.FromSeconds(10.25).Ticks;
            watch.MarkLap();
            watch.MarkLap();
            watch.Toggle();
            ticks += TimeSpan.FromHours(1).Ticks;
            watch.MarkLap();
            if (watch.Laps.Count != 1 || watch.ElapsedTicks != TimeSpan.FromSeconds(10.25).Ticks) return false;

            var paused = new LapStopwatch(watch.Snapshot(), () => ticks, () => now);
            if (paused.Running || paused.ElapsedTicks != watch.ElapsedTicks || paused.Laps.Count != 1) return false;
            paused.Toggle();
            now = now.AddYears(-1);
            ticks += TimeSpan.FromSeconds(4.5).Ticks;
            paused.MarkLap();
            if (paused.Laps.Count != 2 || Format(paused.ElapsedTicks) != "00:00:14.75" ||
                Format(paused.Laps[1] - paused.Laps[0]) != "00:00:04.50") return false;

            var saved = paused.Snapshot();
            now = now.AddSeconds(60);
            var restored = new LapStopwatch(saved, () => ticks, () => now);
            if (!restored.Running || Format(restored.ElapsedTicks) != "00:01:14.75" || restored.Laps.Count != 2) return false;
            restored.Reset();
            return !restored.Running && restored.ElapsedTicks == 0 && restored.Laps.Count == 0;
        }
    }

    internal sealed class StopwatchPage : StackPanel
    {
        private readonly LapStopwatch watch;
        private readonly TextBlock elapsed;
        private readonly TextBlock currentLap;
        private readonly TextBlock state;
        private readonly Button toggle;
        private readonly Button mark;
        private readonly Button reset;
        private readonly ListBox list;
        private readonly TextBlock empty;
        private readonly ObservableCollection<LapRow> rows = new ObservableCollection<LapRow>();
        private readonly DispatcherTimer repaint = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(30)
        };

        private sealed class LapRow
        {
            public string Title { get; set; }
            public string Split { get; set; }
            public string Total { get; set; }
        }

        internal StopwatchPage(LapStopwatch watch, FrameworkElement theme, ResourceDictionary palette)
        {
            this.watch = watch;
            MaxWidth = 640;
            var face = new Border { Padding = new Thickness(18, 20, 18, 17),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14) };
            face.Resources.MergedDictionaries.Add(palette);
            face.SetResourceReference(Border.BackgroundProperty, "TimerFaceBackground");
            face.SetResourceReference(Border.BorderBrushProperty, "PanelLine");
            var display = new StackPanel();
            face.Child = display;
            Children.Add(face);

            state = Caption("");
            state.TextAlignment = TextAlignment.Center;
            AutomationProperties.SetLiveSetting(state, AutomationLiveSetting.Polite);
            display.Children.Add(state);
            elapsed = Caption("");
            elapsed.FontSize = 52;
            elapsed.FontFamily = Widget.CounterFont;
            elapsed.TextAlignment = TextAlignment.Center;
            Typography.SetNumeralAlignment(elapsed, FontNumeralAlignment.Tabular);
            display.Children.Add(new Viewbox { Child = elapsed, StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 3, 0, 2) });
            currentLap = Caption("");
            currentLap.TextAlignment = TextAlignment.Center;
            currentLap.FontFamily = Widget.CounterFont;
            Typography.SetNumeralAlignment(currentLap, FontNumeralAlignment.Tabular);
            display.Children.Add(currentLap);

            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 15, 0, 0) };
            toggle = Action(theme, "StopwatchToggle", "Bắt đầu", watch.Toggle, true);
            mark = Action(theme, "StopwatchLap", "Ghi mốc", watch.MarkLap);
            reset = Action(theme, "StopwatchReset", "Đặt lại", watch.Reset);
            reset.ToolTip = "Xóa thời gian và các vòng của phiên này";
            foreach (var button in new[] { toggle, mark, reset }) buttons.Children.Add(button);
            display.Children.Add(buttons);

            Children.Add(PanelPage.SectionHeading("Các vòng", theme, 15));
            empty = Caption("Bấm Ghi mốc khi đồng hồ đang chạy để lưu thời gian vòng.");
            empty.Margin = new Thickness(4, 3, 0, 5);
            empty.TextWrapping = TextWrapping.Wrap;
            Children.Add(empty);
            var headings = new DockPanel { Margin = new Thickness(8, 3, 20, 5) };
            headings.Children.Add(RightColumn("Tổng thời gian"));
            headings.Children.Add(RightColumn("Thời gian vòng"));
            headings.Children.Add(Caption("Vòng"));
            Children.Add(headings);

            list = new ListBox { Name = "StopwatchLaps", MaxHeight = 252, ItemsSource = rows, ItemTemplate = LapTemplate() };
            list.SetResourceReference(Control.BackgroundProperty, "PanelField");
            list.SetResourceReference(Control.BorderBrushProperty, "PanelLine");
            list.BorderThickness = new Thickness(1);
            ScrollViewer.SetCanContentScroll(list, true);
            ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled);
            AutomationProperties.SetName(list, "Các vòng đã ghi");
            Children.Add(list);

            repaint.Tick += (s, e) => RefreshDigits();
            Loaded += (s, e) => { watch.Changed += RefreshState; RefreshState(); };
            Unloaded += (s, e) => { watch.Changed -= RefreshState; repaint.Stop(); };
            IsVisibleChanged += (s, e) => UpdateRepaint();
            RefreshState();
        }

        private static Button Action(FrameworkElement theme, string name, string label, Action action, bool primary = false)
        {
            var button = TimerReadout.ActionButton(theme, label, 91, primary);
            button.Name = name;
            button.Margin = new Thickness(3);
            button.Click += (s, e) => action();
            return button;
        }

        private static TextBlock Caption(string value)
        {
            var text = new TextBlock { Text = value, FontSize = 13 };
            text.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            return text;
        }

        private static TextBlock RightColumn(string title)
        {
            var text = Caption(title);
            text.Width = 114;
            text.TextAlignment = TextAlignment.Right;
            DockPanel.SetDock(text, Dock.Right);
            return text;
        }

        private static DataTemplate LapTemplate()
        {
            var row = new FrameworkElementFactory(typeof(DockPanel));
            row.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 13, 0));
            foreach (string property in new[] { "Total", "Split", "Title" })
            {
                var text = new FrameworkElementFactory(typeof(TextBlock));
                text.SetBinding(TextBlock.TextProperty, new Binding(property));
                if (property != "Title")
                {
                    text.SetValue(DockPanel.DockProperty, Dock.Right);
                    text.SetValue(FrameworkElement.WidthProperty, 114.0);
                    text.SetValue(TextBlock.TextAlignmentProperty, TextAlignment.Right);
                    text.SetValue(TextBlock.FontFamilyProperty, Widget.CounterFont);
                }
                row.AppendChild(text);
            }
            return new DataTemplate { VisualTree = row };
        }

        private void RefreshDigits()
        {
            long ticks = watch.ElapsedTicks;
            elapsed.Text = LapStopwatch.Format(ticks);
            currentLap.Text = "Vòng " + (watch.Laps.Count + 1) + "   ·   " + LapStopwatch.Format(ticks - watch.LastLapTicks);
        }

        private void RefreshState()
        {
            bool running = watch.Running;
            bool hasElapsed = watch.ElapsedTicks > 0;
            toggle.Content = running ? "Tạm dừng" : hasElapsed ? "Tiếp tục" : "Bắt đầu";
            state.Text = running ? "Đang bấm giờ" : hasElapsed ? "Đã tạm dừng" : "Sẵn sàng";
            mark.IsEnabled = running;
            reset.IsEnabled = running || hasElapsed;
            if (rows.Count > watch.Laps.Count) rows.Clear();
            int previous = rows.Count;
            for (int i = previous; i < watch.Laps.Count; i++)
            {
                long markTicks = watch.Laps[i];
                rows.Add(new LapRow { Title = (i + 1).ToString(CultureInfo.CurrentCulture),
                    Split = LapStopwatch.Format(markTicks - (i == 0 ? 0 : watch.Laps[i - 1])),
                    Total = LapStopwatch.Format(markTicks) });
            }
            empty.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (rows.Count > previous && IsLoaded) list.ScrollIntoView(rows[rows.Count - 1]);
            RefreshDigits();
            UpdateRepaint();
        }

        private void UpdateRepaint()
        {
            if (IsLoaded && IsVisible && watch.Running) repaint.Start();
            else
            {
                repaint.Stop();
                RefreshDigits();
            }
        }
    }
}
