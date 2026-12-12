using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Shell;
using Forms = System.Windows.Forms;

namespace NghiLe
{
    internal sealed class HolidaySetting
    {
        internal const string LunarNewYear = "lunar-new-year";
        internal const string NewYear = "new-year";
        internal const string HungKings = "hung-kings";
        internal const string VietnamCultureDay = "vietnam-culture-day";
        internal const string VietnamCultureDayName = "Ngày Văn hóa Việt Nam";
        internal static readonly HolidaySetting[] PublicHolidays =
        {
            new HolidaySetting(HolidayTheme.NewYear, NewYear, "Tết Dương lịch", 1, 1),
            new HolidaySetting(HolidayTheme.LunarNewYear, LunarNewYear, "Tết Nguyên đán", 1, 1, true),
            new HolidaySetting(HolidayTheme.HungKings, HungKings, "Giỗ Tổ Hùng Vương", 10, 3, true),
            new HolidaySetting(HolidayTheme.Reunification, "reunification", "Giải phóng miền Nam", 30, 4),
            new HolidaySetting(HolidayTheme.LabourDay, "labour-day", "Quốc tế Lao động", 1, 5),
            new HolidaySetting(HolidayTheme.NationalDay, "national-day", "Quốc khánh", 2, 9),
            new HolidaySetting(HolidayTheme.VietnamCultureDay, VietnamCultureDay, VietnamCultureDayName, 24, 11, firstYear: 2026)
        };
        internal static readonly HolidaySetting[] Observances =
        {
            new HolidaySetting(HolidayTheme.MidAutumn, "mid-autumn", "Trung thu", 15, 8, true),
            new HolidaySetting(HolidayTheme.Christmas, "christmas", "Giáng sinh", 25, 12)
        };
        internal static readonly HolidaySetting[] All = PublicHolidays.Concat(Observances).ToArray();

        internal readonly HolidayTheme Theme;
        internal readonly string Id;
        internal readonly string Name;
        internal readonly int Day;
        internal readonly int Month;
        internal readonly bool IsLunar;
        internal readonly int FirstYear;

        private HolidaySetting(HolidayTheme theme, string id, string name, int day, int month, bool isLunar = false, int firstYear = 1)
        {
            Theme = theme;
            Id = id;
            Name = name;
            Day = day;
            Month = month;
            IsLunar = isLunar;
            FirstYear = firstYear;
        }
    }

    internal sealed class SettingsWindow : Window
    {
        internal const double DefaultWidth = 960;
        internal const double DefaultHeight = 820;
        private const double SidebarWidthThreshold = 840;
        private const double TwoCardWidth = 610;
        private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");
        private readonly Dictionary<HolidayTheme, HolidayScene> cardArt = new Dictionary<HolidayTheme, HolidayScene>();
        private Border springArtworkFrame;
        private readonly HolidayScene featuredArt = new HolidayScene(true) { Width = 122, Height = 62 };
        private readonly Viewbox featuredView;
        private readonly Grid artworkPanel;
        private HolidayTheme? featuredTheme;
        internal DateTime FeaturedDay { get; private set; }
        private readonly TabItem holidaysTab;
        private readonly TabItem upcomingTab;
        private readonly TabItem timerTab;
        private UpcomingPage upcomingPage;
        private readonly TextBlock selectedCount;
        private readonly TextBlock occurrenceStatus;
        private readonly TextBlock occurrenceName;
        private readonly TextBlock occurrenceDate;
        private readonly TextBlock occurrenceYear;
        private readonly TextBlock occurrenceDetail;
        private readonly TextBlock occurrenceCountdown;
        private readonly Border occurrenceCountdownBadge;
        private readonly Border occurrenceStamp;
        private readonly Settings settings;
        private readonly Action persist;
        private readonly Brush gold;
        private readonly Brush ink;
        private readonly Brush muted;
        private readonly ToggleButton springSwitch;

        internal SettingsWindow(Window owner, Settings settings, ResourceDictionary theme, Action saveSelection, Action scheduleSave,
            CheckBox versionSwitch, Func<FrameworkElement> createOptions, Func<FrameworkElement> createPet,
            Func<ResourceDictionary, FrameworkElement> createMusic,
            Func<FrameworkElement> createTimer,
            Action<bool> setSpringStyle, Func<PersonalDate[], bool> savePersonalDates,
            Func<string, int, bool> saveReminder, Func<string, bool, bool> savePin, Action<PersonalDate> openPersonalTimer)
        {
            this.settings = settings;
            this.persist = saveSelection;
            Owner = owner;
            Title = "Cài đặt · " + Widget.ProductName;
            ShowInTaskbar = false;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            UseLayoutRounding = true;
            FontFamily = new FontFamily("Segoe UI");
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            Resources.MergedDictionaries.Add(theme);
            Background = (Brush)FindResource("PanelCanvas");
            gold = (Brush)FindResource("PanelGold");
            ink = (Brush)FindResource("PanelInk");
            muted = (Brush)FindResource("PanelMuted");
            springSwitch = new ToggleButton
            {
                Style = (Style)FindResource("SpringStyleSwitch"), HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 50, 12),
                IsChecked = settings.ApricotNewYear,
                ToolTip = "Đổi giao diện Tết giữa cành đào và cành mai"
            };
            AutomationProperties.SetName(springSwitch, "Giao diện Tết: cành mai");
            AutomationProperties.SetHelpText(springSwitch, "Bật để chọn cành mai, tắt để chọn cành đào.");
            RoutedEventHandler springChanged = (s, e) =>
            {
                setSpringStyle(springSwitch.IsChecked == true);
                RefreshHolidayArt();
            };
            springSwitch.Checked += springChanged;
            springSwitch.Unchecked += springChanged;
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 0, ResizeBorderThickness = new Thickness(6),
                GlassFrameThickness = new Thickness(0)
            });

            SizeChanged += (s, e) =>
            {
                if (!IsLoaded || !IsVisible) return;
                settings.SettingsWidth = Width;
                settings.SettingsHeight = Height;
                scheduleSave();
            };
            KeyDown += (s, e) =>
            {
                if (e.Key != Key.Escape && e.Key != Key.F2) return;
                e.Handled = true;
                Close();
            };
            KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);

            var shell = new DockPanel();
            var titleBar = CreateTitleBar(versionSwitch);
            titleBar.Margin = new Thickness(22, 17, 22, 15);
            DockPanel.SetDock(titleBar, Dock.Top);
            shell.Children.Add(titleBar);
            var titleRule = GoldRule(.65);
            titleRule.Margin = new Thickness(22, 0, 22, 14);
            DockPanel.SetDock(titleRule, Dock.Top);
            shell.Children.Add(titleRule);
            Content = new Border { Child = shell, BorderBrush = (Brush)FindResource("PanelLine"),
                BorderThickness = new Thickness(1), Background = Background };

            var done = ActionButton("Xong", 100);
            done.Style = (Style)FindResource("PanelPrimary");
            done.ToolTip = "Quay về đồng hồ (Esc)";
            done.Click += (s, e) => Close();
            var footer = new DockPanel();
            DockPanel.SetDock(done, Dock.Right);
            footer.Children.Add(done);
            selectedCount = Label("", 13, muted);
            selectedCount.VerticalAlignment = VerticalAlignment.Center;
            selectedCount.FontWeight = FontWeights.SemiBold;
            footer.Children.Add(selectedCount);
            UpdateSelectedCount();

            var footerFrame = new Border { Child = footer, BorderBrush = (Brush)FindResource("PanelDivider"),
                Background = (Brush)FindResource("PanelRail"), BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(22, 10, 22, 10) };
            DockPanel.SetDock(footerFrame, Dock.Bottom);
            shell.Children.Add(footerFrame);

            occurrenceStatus = Label("", 11, gold);
            occurrenceStatus.Name = "OccurrenceStatus";
            occurrenceStatus.FontWeight = FontWeights.SemiBold;
            occurrenceName = Label("", 31, ink, Widget.DisplayFont);
            occurrenceName.Margin = new Thickness(0, 3, 0, 6);
            occurrenceDetail = Label("", 13, muted);
            occurrenceDetail.VerticalAlignment = VerticalAlignment.Center;
            occurrenceCountdown = Label("", 12, gold);
            occurrenceCountdown.FontWeight = FontWeights.SemiBold;
            occurrenceCountdownBadge = new Border { Child = occurrenceCountdown, CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 0, 9, 0),
                Background = (Brush)FindResource("PanelInset"), BorderBrush = (Brush)FindResource("PanelDivider"),
                BorderThickness = new Thickness(1) };
            featuredView = new Viewbox { Child = featuredArt, Width = 166, Height = 86,
                VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            artworkPanel = CreateArtworkPanel();
            var stampInk = (Brush)FindResource("PanelOnGold");
            occurrenceDate = Label("", 25, stampInk, Widget.DisplayFont);
            occurrenceDate.TextWrapping = TextWrapping.NoWrap;
            occurrenceDate.Name = "OccurrenceDate";
            Typography.SetNumeralAlignment(occurrenceDate, FontNumeralAlignment.Tabular);
            occurrenceYear = Label("", 12, stampInk, Widget.CounterFont);
            occurrenceStamp = CreateDateStamp();

            var body = new StackPanel();
            body.Children.Add(CreateCalendarHeader());
            AddGroup(body, "Ngày nghỉ lễ", HolidaySetting.PublicHolidays);
            AddGroup(body, "Ngày kỷ niệm", HolidaySetting.Observances);

            var tabs = new TabControl { Style = (Style)FindResource("SettingsTabs") };
            var calendarIcon = "M 2 4 H 14 V 14 H 2 Z M 2 7 H 14 M 5 2 V 5 M 11 2 V 5 M 5.5 10.5 H 10.5";
            holidaysTab = NavigationTab("HolidaysTab", "Ngày lễ", calendarIcon);
            holidaysTab.Content = PanelPage.Scroll(body);
            upcomingTab = NavigationTab("UpcomingTab", "Sắp tới", "M 4 2 V 14 M 4 4 H 13 M 4 8 H 10 M 4 12 H 13 M 1 4 H 2 M 1 8 H 2 M 1 12 H 2");
            var personalDatesTab = NavigationTab("PersonalDatesTab", "Thêm ngày", "M 2 3 H 14 V 14 H 2 Z M 2 6 H 14 M 8 8 V 12 M 6 10 H 10");
            var optionsTab = NavigationTab("OptionsTab", "Tùy chọn", "M 2 3 H 14 M 2 8 H 14 M 2 13 H 14 M 5 1 V 5 M 10 6 V 10 M 6 11 V 15");
            var petTab = createPet == null ? null : NavigationTab("PetTab", "Thú cưng", "M 2 5 L 3 1 L 6 4 H 10 L 13 1 L 14 5 V 10 Q 14 14 8 14 Q 2 14 2 10 Z M 5 8 H 5.5 M 10.5 8 H 11 M 7 11 H 9");
            var musicTab = NavigationTab("MusicTab", "Nhạc", "M 6 12 V 4 L 14 2 V 10 M 6 12 C 6 10 2 10 2 12 C 2 14 6 14 6 12 M 14 10 C 14 8 10 8 10 10 C 10 12 14 12 14 10");
            tabs.Items.Add(holidaysTab);
            tabs.Items.Add(upcomingTab);
            tabs.Items.Add(personalDatesTab);
            tabs.Items.Add(optionsTab);
            if (petTab != null) tabs.Items.Add(petTab);
            tabs.Items.Add(musicTab);
            timerTab = NavigationTab("TimerTab", "Hẹn giờ", "M 6 1 H 10 M 8 1 V 3 M 8 3 A 5.5 5.5 0 1 1 7.99 3 M 8 5 V 8 L 10 9 M 12 4 L 14 2");
            tabs.Items.Add(timerTab);
            tabs.SelectionChanged += (s, e) =>
            {
                if (e.Source != tabs) return;
                if (upcomingTab.IsSelected)
                {
                    if (upcomingPage == null)
                    {
                        upcomingPage = new UpcomingPage(settings, theme, saveReminder, savePin, () => Open(false));
                        upcomingTab.Content = PanelPage.Scroll(upcomingPage);
                    }
                    upcomingPage.Refresh(DateTimeOffset.UtcNow.ToOffset(HolidayCountdown.VietnamOffset));
                }
                if (personalDatesTab.IsSelected && personalDatesTab.Content == null)
                    personalDatesTab.Content = PanelPage.Scroll(new PersonalDatesPage(settings, theme, savePersonalDates, openPersonalTimer));
                if (optionsTab.IsSelected && optionsTab.Content == null) optionsTab.Content = createOptions();
                if (petTab != null && petTab.IsSelected && petTab.Content == null) petTab.Content = createPet();
                if (musicTab.IsSelected && musicTab.Content == null) musicTab.Content = createMusic(theme);
                if (timerTab.IsSelected && timerTab.Content == null) timerTab.Content = createTimer();
                selectedCount.Visibility = holidaysTab.IsSelected ? Visibility.Visible : Visibility.Collapsed;
            };
            tabs.SelectedItem = holidaysTab;
            shell.SizeChanged += (s, e) =>
            {
                var placement = e.NewSize.Width >= SidebarWidthThreshold && e.NewSize.Height >= 480 ? Dock.Left : Dock.Top;
                if (tabs.TabStripPlacement != placement) tabs.TabStripPlacement = placement;
            };
            shell.Children.Add(tabs);
        }

        private TabItem NavigationTab(string name, string title, string icon)
        {
            var geometry = Geometry.Parse(icon);
            geometry.Freeze();
            return new TabItem { Name = name, Header = title, Tag = geometry, ToolTip = title,
                Style = (Style)FindResource("SettingsTab") };
        }

        private void SizeToMonitor()
        {
            var source = PresentationSource.FromVisual(Owner);
            var screen = Forms.Screen.FromHandle(new WindowInteropHelper(Owner).Handle);
            var area = screen.WorkingArea;
            var fromDevice = source == null ? Matrix.Identity : source.CompositionTarget.TransformFromDevice;
            var start = fromDevice.Transform(new Point(area.Left, area.Top));
            var end = fromDevice.Transform(new Point(area.Right, area.Bottom));
            MinWidth = Math.Min(540, end.X - start.X);
            MinHeight = Math.Min(360, end.Y - start.Y);
            Width = ClampSize(settings.SettingsWidth, MinWidth, end.X - start.X, DefaultWidth);
            Height = ClampSize(settings.SettingsHeight, MinHeight, end.Y - start.Y, DefaultHeight);
            Left = start.X + (end.X - start.X - Width) / 2;
            Top = start.Y + (end.Y - start.Y - Height) / 2;
        }

        private static double ClampSize(double value, double min, double max, double fallback)
        {
            return Math.Max(min, Math.Min(max, double.IsNaN(value) || value <= 0 ? fallback : value));
        }

        internal void Open(bool upcoming, bool timer = false)
        {
            springSwitch.IsChecked = settings.ApricotNewYear;
            var tab = timer ? timerTab : upcoming ? upcomingTab : holidaysTab;
            tab.IsSelected = true;
            if (!IsVisible)
            {
                SizeToMonitor();
                Show();
            }
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            tab.Focus();
        }

        internal void OpenMonthCalendar(DateTimeOffset local)
        {
            Open(true);
            upcomingPage.ShowCalendar(true, local);
        }

        internal void RefreshUpcoming(DateTimeOffset local, bool force = false)
        {
            if (upcomingPage != null && upcomingTab.IsSelected && (force || upcomingPage.LocalDay != local.Date))
                upcomingPage.Refresh(local);
        }

        private Border GoldRule(double peakOpacity)
        {
            var mask = new LinearGradientBrush(Colors.Transparent, Colors.Transparent, new Point(0, 0), new Point(1, 0));
            mask.GradientStops.Insert(1, new GradientStop(Colors.White, .5));
            mask.Freeze();
            return new Border { Height = 1, Background = gold, OpacityMask = mask,
                Opacity = peakOpacity, IsHitTestVisible = false };
        }

        private DockPanel CreateTitleBar(CheckBox versionSwitch)
        {
            var bar = new DockPanel();
            var close = ActionButton("×", 36);
            close.Height = 36;
            close.FontSize = 23;
            close.VerticalAlignment = VerticalAlignment.Center;
            close.Background = (Brush)FindResource("PanelRail");
            close.BorderBrush = (Brush)FindResource("PanelDivider");
            close.ToolTip = "Đóng cài đặt (Esc)";
            AutomationProperties.SetName(close, "Đóng cài đặt");
            close.Click += (s, e) => Close();
            DockPanel.SetDock(close, Dock.Right);
            bar.Children.Add(close);
            versionSwitch.MinHeight = 36;
            versionSwitch.FontSize = 13;
            versionSwitch.VerticalAlignment = VerticalAlignment.Center;
            versionSwitch.Margin = new Thickness(0, 0, 8, 0);
            DockPanel.SetDock(versionSwitch, Dock.Right);
            bar.Children.Add(versionSwitch);
            var caption = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var seal = new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(11),
                BorderBrush = (Brush)FindResource("PanelLine"), BorderThickness = new Thickness(1),
                Background = (Brush)FindResource("PanelSelected"), Margin = new Thickness(0, 0, 12, 0),
                Child = new Path { Width = 23, Height = 23, Stretch = Stretch.Uniform, Stroke = gold, StrokeThickness = 1.35,
                    StrokeLineJoin = PenLineJoin.Round, Data = Geometry.Parse("M 2 4 H 18 V 18 H 2 Z M 2 7 H 18 M 6 2 V 5 M 14 2 V 5 M 10 9 L 12.5 12 L 10 15 L 7.5 12 Z") } };
            caption.Children.Add(seal);
            var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            words.Children.Add(Label(Widget.ProductName, 25, ink, Widget.DisplayFont));
            words.Children.Add(Label("Cài đặt", 12, muted));
            caption.Children.Add(words);
            var dragArea = new Border { Child = caption, Background = Brushes.Transparent };
            dragArea.MouseLeftButtonDown += (s, e) => DragMove();
            bar.Children.Add(dragArea);
            return bar;
        }

        private FrameworkElement CreateCalendarHeader()
        {
            var heading = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            heading.Children.Add(occurrenceStatus);
            heading.Children.Add(occurrenceName);
            var meta = new WrapPanel();
            meta.Children.Add(occurrenceCountdownBadge);
            meta.Children.Add(occurrenceDetail);
            heading.Children.Add(meta);

            var body = new DockPanel();
            DockPanel.SetDock(artworkPanel, Dock.Right);
            body.Children.Add(artworkPanel);
            DockPanel.SetDock(occurrenceStamp, Dock.Right);
            body.Children.Add(occurrenceStamp);
            body.Children.Add(heading);
            body.SizeChanged += (s, e) =>
            {
                bool narrow = e.NewSize.Width < 510;
                artworkPanel.Width = narrow ? 114 : 182;
                featuredView.Width = narrow ? 108 : 166;
                occurrenceName.FontSize = narrow ? 26 : 31;
            };
            return new Border { Child = body, MinHeight = 144, Padding = new Thickness(18, 13, 13, 13),
                Background = (Brush)FindResource("PanelCalendar"), BorderBrush = (Brush)FindResource("PanelLine"),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16) };
        }

        private Grid CreateArtworkPanel()
        {
            var panel = new Grid { Width = 182, MinHeight = 110, ClipToBounds = true, IsHitTestVisible = false };
            panel.Children.Add(new Ellipse { Width = 142, Height = 110, Fill = (Brush)FindResource("PanelCalendarGlow") });
            foreach (int diameter in new[] { 75, 99 })
            {
                panel.Children.Add(new Ellipse { Width = diameter, Height = diameter, Stroke = gold,
                    StrokeThickness = 1, Opacity = .22 });
            }
            panel.Children.Add(featuredView);
            return panel;
        }

        private Border CreateDateStamp()
        {
            var paper = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            occurrenceDate.TextAlignment = occurrenceYear.TextAlignment = TextAlignment.Center;
            occurrenceDate.FontWeight = FontWeights.SemiBold;
            paper.Children.Add(occurrenceDate);
            paper.Children.Add(new Border { Width = 43, Height = 1, Background = occurrenceDate.Foreground,
                Opacity = .3, Margin = new Thickness(0, 1, 0, 3) });
            paper.Children.Add(occurrenceYear);
            var sheet = new Grid();
            sheet.Children.Add(new Border { Background = (Brush)FindResource("PanelInset"),
                Margin = new Thickness(4, 9, 0, 0), CornerRadius = new CornerRadius(9) });
            sheet.Children.Add(new Border { Child = paper, Background = (Brush)FindResource("PanelDatePaper"),
                Padding = new Thickness(3, 8, 3, 3), Margin = new Thickness(0, 4, 4, 4), CornerRadius = new CornerRadius(9) });
            foreach (var side in new[] { HorizontalAlignment.Left, HorizontalAlignment.Right })
                sheet.Children.Add(new Border { Width = 4, Height = 10, CornerRadius = new CornerRadius(2),
                    Margin = new Thickness(19, 0, 23, 0), Background = gold, BorderBrush = occurrenceDate.Foreground,
                    BorderThickness = new Thickness(1), HorizontalAlignment = side, VerticalAlignment = VerticalAlignment.Top });
            return new Border { Child = sheet, Width = 82, Height = 80, Margin = new Thickness(10, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center };
        }

        internal void RefreshHolidayArt()
        {
            foreach (var entry in cardArt)
                ShowHolidayArt(entry.Value, entry.Key);
            PaintHolidayArtworkFrame(springArtworkFrame, HolidayTheme.LunarNewYear);
            ShowHolidayArt(featuredArt, featuredTheme);
        }

        private void ShowHolidayArt(HolidayScene scene, HolidayTheme? theme)
        {
            scene.SetMotionVersion(settings.MotionV2);
            scene.ShowTheme(theme, theme == HolidayTheme.LunarNewYear && settings.ApricotNewYear, settings.Use3D);
        }

        internal void ShowOccurrence(HolidayOccurrence? occurrence, DateTime today, string unavailable)
        {
            FeaturedDay = today;
            featuredTheme = occurrence.HasValue ? (HolidayTheme?)occurrence.Value.Theme : null;
            ShowHolidayArt(featuredArt, featuredTheme);
            artworkPanel.Visibility = occurrenceStamp.Visibility = occurrenceDetail.Visibility = occurrenceCountdownBadge.Visibility =
                occurrence.HasValue ? Visibility.Visible : Visibility.Collapsed;
            if (!occurrence.HasValue)
            {
                bool missingDates = unavailable == "Hết dữ liệu lịch";
                occurrenceStatus.Text = missingDates ? "HẾT DỮ LIỆU LỊCH" : "CHƯA CHỌN DỊP";
                occurrenceName.Text = missingDates ? "Chọn một dịp khác để tiếp tục" : "Chọn một dịp để bắt đầu đếm ngược";
                return;
            }

            var item = occurrence.Value;
            occurrenceStatus.Text = today < item.Date.Date ? "ĐANG ĐẾM NGƯỢC" :
                today <= item.LastDay.Date ? "ĐANG DIỄN RA" : "ĐÃ QUA";
            occurrenceName.Text = item.Name;
            occurrenceDate.Text = item.Date.ToString("dd/MM", CultureInfo.InvariantCulture);
            occurrenceYear.Text = item.Date.ToString("yyyy", CultureInfo.InvariantCulture);
            occurrenceDetail.Text = item.Date.ToString("dddd", Vietnamese) + " · Giờ Việt Nam";
            occurrenceCountdownBadge.Visibility = today <= item.Date.Date ? Visibility.Visible : Visibility.Collapsed;
            occurrenceCountdown.Text = OccasionReminders.CountdownLabel(item, today);
        }

        private void UpdateSelectedCount()
        {
            int total = HolidaySetting.All.Length;
            int count = HolidaySetting.All.Count(item => settings.SelectedHolidays.Contains(item.Id));
            selectedCount.Text = string.Format("Đã chọn {0}/{1} dịp", count, total);
        }

        private void AddGroup(StackPanel body, string title, HolidaySetting[] items)
        {
            body.Children.Add(PanelPage.SectionHeading(title, this, 17));
            var cards = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, 0) };
            cards.SizeChanged += (s, e) => cards.Columns = e.NewSize.Width >= TwoCardWidth ? 2 : 1;
            body.Children.Add(cards);
            var style = (Style)FindResource("HolidayRow");
            foreach (var item in items)
            {
                var input = new CheckBox { Style = style, Content = CreateHolidayContent(item),
                    IsChecked = settings.SelectedHolidays.Contains(item.Id) };
                AutomationProperties.SetName(input, string.Format("{0}, {1}/{2}{3}",
                    item.Name, item.Day, item.Month, item.IsLunar ? " âm lịch" : ""));
                RoutedEventHandler update = (s, e) =>
                {
                    settings.SelectedHolidays = input.IsChecked == true
                        ? settings.SelectedHolidays.Union(new[] { item.Id }).ToArray()
                        : settings.SelectedHolidays.Where(id => id != item.Id).ToArray();
                    UpdateSelectedCount();
                    persist();
                };
                input.Checked += update;
                input.Unchecked += update;
                var card = new Grid { Margin = new Thickness(4, 0, 4, 6) };
                card.Children.Add(input);
                if (item.Theme == HolidayTheme.LunarNewYear) card.Children.Add(springSwitch);
                cards.Children.Add(card);
            }
        }

        private FrameworkElement CreateHolidayContent(HolidaySetting item)
        {
            var scene = new HolidayScene(true) { Width = 122, Height = 62 };
            cardArt.Add(item.Theme, scene);
            ShowHolidayArt(scene, item.Theme);
            var illustration = new Border { Width = 79, Height = 52, CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(3, 0, 0, 0), Margin = new Thickness(0, 0, 12, 0),
                Child = new Viewbox { Child = scene, Margin = new Thickness(3) } };
            PaintHolidayArtworkFrame(illustration, item.Theme);
            if (item.Theme == HolidayTheme.LunarNewYear) springArtworkFrame = illustration;
            var content = new DockPanel();
            DockPanel.SetDock(illustration, Dock.Left);
            content.Children.Add(illustration);
            var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var name = Label(item.Name, 15, ink);
            name.FontWeight = FontWeights.SemiBold;
            details.Children.Add(name);
            var date = Label(string.Format(Vietnamese, "{0:00}/{1:00} · {2}", item.Day, item.Month,
                item.IsLunar ? "Âm lịch" : "Dương lịch"), 12, muted);
            date.Margin = new Thickness(0, 3, item.Theme == HolidayTheme.LunarNewYear ? springSwitch.Width + 5 : 0, 0);
            details.Children.Add(date);
            content.Children.Add(details);
            return content;
        }

        private void PaintHolidayArtworkFrame(Border frame, HolidayTheme theme)
        {
            frame.Background = Widget.HolidayGlassPaint(theme, settings.ApricotNewYear);
            frame.BorderBrush = Widget.HolidayAccentPaint(theme, settings.ApricotNewYear);
        }

        private static TextBlock Label(string text, double fontSize, Brush foreground = null, FontFamily font = null)
        {
            var label = new TextBlock { Text = text, FontSize = fontSize, TextWrapping = TextWrapping.Wrap };
            if (foreground != null) label.Foreground = foreground;
            if (font != null) label.FontFamily = font;
            return label;
        }

        private Button ActionButton(string text, double width)
        {
            return new Button { Content = text, Width = width, Height = 40, FontSize = 14,
                Style = (Style)FindResource("SettingsAction") };
        }

    }
}
