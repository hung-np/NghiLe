using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NghiLe
{
    internal sealed partial class Widget
    {
        private static readonly FontFamily Version2Labels = new FontFamily("Segoe UI, Arial");
        private static readonly Brush Version2Ink = ColorBrush("#F5F1EA");
        private static readonly Color Version2Slate = ReadColor("#171B23");
        private readonly Border v2ArtworkWell = new Border { IsHitTestVisible = false, Visibility = Visibility.Collapsed,
            CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1) };
        private readonly Border v2ClockRail = new Border { IsHitTestVisible = false, Visibility = Visibility.Collapsed,
            CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1) };
        private bool v2FaceActive;

        private void ApplyVersion2Face()
        {
            v2FaceActive = true;
            bool wide = config.Horizontal;
            bool pinned = PinsVisible;
            bool largeDigits = EnlargeDigits;
            face.RowDefinitions.Clear();
            face.ColumnDefinitions.Clear();
            foreach (UIElement item in face.Children)
            {
                Grid.SetRow(item, 0);
                Grid.SetColumn(item, 0);
            }
            face.Margin = new Thickness(0);
            face.VerticalAlignment = VerticalAlignment.Stretch;
            face.HorizontalAlignment = HorizontalAlignment.Stretch;
            inlay.Visibility = Visibility.Collapsed;
            divider.Visibility = Visibility.Collapsed;
            controls.HorizontalAlignment = HorizontalAlignment.Right;
            controls.Margin = new Thickness(0, 6, 4, 0);
            foreach (Button button in controls.Children)
            {
                button.MinWidth = 24;
                button.MinHeight = 24;
                button.Padding = new Thickness(4, 0, 4, 0);
            }

            Rect art, headline, quantity, times;
            if (wide)
            {
                art = largeDigits ? new Rect(258, 9, 90, 64) : new Rect(243, 9, 105, 64);
                headline = new Rect(14, pinned ? 5 : 10, largeDigits ? 122 : 113, 17);
                quantity = largeDigits ? new Rect(11, pinned ? 20 : 27, 124, pinned ? 30 : 50)
                    : new Rect(14, pinned ? 21 : 28, 119, pinned ? 27 : 43);
                times = largeDigits ? new Rect(139, pinned ? 5 : 17, 115, pinned ? 43 : 48)
                    : new Rect(138, pinned ? 7 : 20, 96, pinned ? 37 : 43);
            }
            else
            {
                art = celebrating ? new Rect(12, 21, 174, 98) :
                    new Rect(12, compact ? 35 : 38, 174, pinned ? 67 : 80);
                headline = new Rect(14, 11, 170, 21);
                quantity = new Rect(14, pinned ? 105 : 118, 170, pinned ? 56 : 71);
                times = new Rect(12, pinned ? 164 : 190, 174, pinned ? 34 : 35);
                if (largeDigits)
                {
                    if (!celebrating) art = new Rect(12, 35, 174, pinned ? 52 : 64);
                    quantity = new Rect(14, pinned ? 89 : 101, 170, pinned ? 80 : 90);
                    times = new Rect(12, pinned ? 171 : 194, 174, pinned ? 40 : 44);
                }
            }

            PlaceVersion2(v2ArtworkWell, art);
            v2ArtworkWell.Visibility = displayedTheme.HasValue ? Visibility.Visible : Visibility.Collapsed;
            holidayScene.SetEditorialArtwork(new Rect(art.X + 1, art.Y + 1, art.Width - 2, art.Height - 2));
            PlaceVersion2(titleLabel, headline);
            PlaceVersion2(dayCount, quantity);
            if (wide && largeDigits)
            {
                dayCount.Width = double.NaN;
                dayCount.HorizontalAlignment = HorizontalAlignment.Center;
                dayCount.Margin = new Thickness(quantity.X, quantity.Y, WidgetSize.HorizontalWidth - 2 - quantity.Right, 0);
            }
            PlaceVersion2(clock, times);
            PlaceVersion2(v2ClockRail, times);
            v2ClockRail.Visibility = celebrating ? Visibility.Collapsed : Visibility.Visible;

            year.FontFamily = Version2Labels;
            year.FontWeight = FontWeights.SemiBold;
            year.FontSize = wide ? 12.5 : compact ? 17 : 15;
            year.MaxWidth = headline.Width * 1.25;
            ((Viewbox)titleLabel.Children[0]).HorizontalAlignment = HorizontalAlignment.Left;
            year.TextAlignment = TextAlignment.Left;
            bool stackDay = largeDigits && !wide;
            dayCount.Orientation = stackDay ? Orientation.Vertical : Orientation.Horizontal;
            days.Height = stackDay ? quantity.Height - 15 : quantity.Height;
            days.FontFamily = CounterFont;
            days.FontWeight = FontWeights.SemiBold;
            days.TextAlignment = stackDay ? TextAlignment.Center : TextAlignment.Left;
            dayUnit.Margin = new Thickness(stackDay ? 0 : largeDigits ? 5 : 9, 0, 0, wide ? 0 : 1);
            dayUnit.VerticalAlignment = VerticalAlignment.Center;
            dayUnit.TextAlignment = stackDay ? TextAlignment.Center : TextAlignment.Left;
            dayUnit.TextWrapping = TextWrapping.Wrap;
            dayUnit.FontSize = wide ? 8.5 : compact ? 12 : 10.5;

            for (int i = 0; i < time.Length; i++)
            {
                var cell = (Border)clock.Children[i];
                cell.Margin = new Thickness(0, 2, 0, 2);
                cell.CornerRadius = new CornerRadius(0);
                cell.BorderThickness = i == 0 ? new Thickness(0) : new Thickness(1, 0, 0, 0);
                ((StackPanel)cell.Child).VerticalAlignment = VerticalAlignment.Center;
                time[i].FontFamily = CounterFont;
                time[i].FontSize = largeDigits ? (pinned ? 21 : wide ? 23 : 24) : wide || pinned ? 17 : 18.5;
                clockUnits[i].FontSize = wide ? 7.25 : 8;
            }

            PlaceVersion2(dateStatus, new Rect(14, pinned ? 200 : 229, 170, 15));
            dateStatus.TextAlignment = TextAlignment.Left;
            dateStatus.FontSize = 9;
            dateStatus.Visibility = wide || compact ? Visibility.Collapsed : Visibility.Visible;

            greeting.Margin = wide ? new Thickness(14, 5, 124, pinned ? 30 : 0)
                : new Thickness(15, 118, 15, pinned ? 42 : 16);
            greetingText.HorizontalAlignment = HorizontalAlignment.Left;
            greetingText.FontFamily = Version2Labels;
            greetingText.FontWeight = FontWeights.SemiBold;
            greetingText.TextAlignment = TextAlignment.Left;
            greetingText.FontSize = wide ? (pinned ? 15 : 19) : 24;
            greetingDetail.HorizontalAlignment = HorizontalAlignment.Left;
            greetingDetail.TextAlignment = TextAlignment.Left;
            pinnedBar.Margin = new Thickness(12, 0, wide ? 122 : 12, PinBarBottom);
            if (unavailableStatus != null) year.Text = wide || compact ? unavailableStatus : ProductName;
            UpdateDayPresentation();
        }

        private static void PlaceVersion2(FrameworkElement element, Rect area)
        {
            element.HorizontalAlignment = HorizontalAlignment.Left;
            element.VerticalAlignment = VerticalAlignment.Top;
            element.Margin = new Thickness(area.X, area.Y, 0, 0);
            element.Width = area.Width;
            element.Height = area.Height;
        }

        private void UpdateVersion2Number(bool wideNumber)
        {
            var digits = days.Text.Length;
            bool wide = config.Horizontal;
            if (wide)
            {
                days.FontSize = PinsVisible ? (wideNumber ? 22 : 29) : wideNumber ? 28 : digits == 3 ? 34 : 42;
                if (EnlargeDigits) days.FontSize += wideNumber ? 2 : 4;
                dayUnit.MaxWidth = Math.Min(60, Math.Max(37, 109 - digits * days.FontSize * .57));
            }
            else
            {
                days.FontSize = PinsVisible ? (wideNumber ? 41 : 54) : wideNumber ? 49 : compact ? 67 : 63;
                if (EnlargeDigits) days.FontSize += wideNumber ? 5 : 7;
                dayUnit.MaxWidth = EnlargeDigits ? dayCount.Width : Math.Min(82, Math.Max(42, 163 - digits * days.FontSize * .54));
            }
        }

        private void RestoreOriginalFace()
        {
            if (!v2FaceActive) return;
            v2FaceActive = false;
            v2ClockRail.Visibility = v2ArtworkWell.Visibility = Visibility.Collapsed;
            inlay.Visibility = divider.Visibility = Visibility.Visible;
            holidayScene.SetEditorialArtwork(Rect.Empty);
            controls.HorizontalAlignment = HorizontalAlignment.Left;
            controls.Margin = new Thickness(7, 6, 0, 0);
            foreach (Button button in controls.Children)
            {
                button.ClearValue(Control.TemplateProperty);
                button.ClearValue(MinWidthProperty);
                button.MinHeight = 22;
                button.Padding = new Thickness(6, 2, 6, 2);
            }
            ClearClockMotion();
            bool wide = config.Horizontal;

            foreach (var element in new FrameworkElement[] { titleLabel, dayCount, clock, dateStatus })
            {
                element.ClearValue(WidthProperty);
                element.ClearValue(HeightProperty);
                element.ClearValue(HorizontalAlignmentProperty);
                element.ClearValue(VerticalAlignmentProperty);
            }
            titleLabel.VerticalAlignment = wide ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            titleLabel.Margin = wide ? new Thickness(8, 0, 4, 6) : new Thickness(0, 0, 0, 3);
            ((Viewbox)titleLabel.Children[0]).HorizontalAlignment = HorizontalAlignment.Center;
            year.TextAlignment = TextAlignment.Center;
            year.FontFamily = DisplayFont;
            year.FontWeight = FontWeights.Normal;
            dayCount.Orientation = Orientation.Vertical;
            dayCount.VerticalAlignment = VerticalAlignment.Center;
            days.FontFamily = DisplayFont;
            days.FontWeight = FontWeights.Normal;
            days.TextAlignment = TextAlignment.Center;
            dayUnit.Margin = new Thickness(0);
            dayUnit.ClearValue(MaxWidthProperty);
            dayUnit.ClearValue(VerticalAlignmentProperty);
            dayUnit.TextWrapping = TextWrapping.NoWrap;
            dayUnit.TextAlignment = TextAlignment.Center;
            clock.VerticalAlignment = VerticalAlignment.Center;

            for (int i = 0; i < time.Length; i++)
            {
                var cell = (Border)clock.Children[i];
                cell.Margin = new Thickness(2, 0, 2, 0);
                cell.CornerRadius = new CornerRadius(7);
                cell.BorderThickness = new Thickness(1);
                ((StackPanel)cell.Child).ClearValue(VerticalAlignmentProperty);
                time[i].FontFamily = wide ? DisplayFont : CounterFont;
                clockUnits[i].FontSize = 8.75;
            }

            dateStatus.HorizontalAlignment = HorizontalAlignment.Center;
            dateStatus.TextAlignment = TextAlignment.Center;
            greetingText.FontFamily = DisplayFont;
            greetingText.FontWeight = FontWeights.Normal;
            greetingText.HorizontalAlignment = greetingDetail.HorizontalAlignment = HorizontalAlignment.Center;
            greetingText.TextAlignment = greetingDetail.TextAlignment = TextAlignment.Center;
        }

        private Brush Version2Glass()
        {
            double density = config.Glass / 100.0;
            bool wide = config.Horizontal;
            var tinted = PanelPage.Blend(Version2Slate, currentPalette.Shade, .21);
            var fill = new LinearGradientBrush(Tint(tinted, .69 + density * .31),
                Tint(ReadColor("#0A0C12"), .80 + density * .20),
                new Point(0, 0), wide ? new Point(1, .35) : new Point(.26, 1));
            fill.GradientStops.Insert(1, new GradientStop(Tint(Version2Slate, .74 + density * .26), .49));
            var wash = LacquerGlow(currentPalette.Reflection, wide ? new Point(.84, .23) : new Point(.45, .20),
                wide ? new Size(.34, .79) : new Size(.76, .52), .29 + density * .12);
            BrightenWidgetGradient(fill);
            BrightenWidgetGradient(wash);
            var aperture = new RectangleGeometry(new Rect(0, 0, 1, 1));
            var layers = new DrawingGroup();
            layers.Children.Add(new GeometryDrawing(fill, null, aperture));
            layers.Children.Add(new GeometryDrawing(wash, null, aperture));
            var glassPaint = new DrawingBrush(layers) { Stretch = Stretch.Fill };
            glassPaint.Freeze();
            return glassPaint;
        }

        private void ApplyVersion2Palette()
        {
            var accent = currentPalette.Accent;
            var panel = PanelPage.Blend(Version2Slate, currentPalette.Shade, .24);
            glass.BorderBrush = SatinTrim(Version2Slate, accent, .61, .26);
            v2ArtworkWell.BorderBrush = SatinTrim(panel, accent, .44, .24);
            v2ArtworkWell.Background = LacquerGlow(BrightenWidgetColor(accent), new Point(.57, .75), new Size(.78, .92), .25);
            var railTop = PanelPage.Blend(panel, accent, .15);
            var railBottom = PanelPage.Blend(panel, ReadColor("#090C11"), .46);
            v2ClockRail.Background = new LinearGradientBrush(railTop, railBottom, 90);
            v2ClockRail.BorderBrush = SatinTrim(panel, accent, .40, .22);
            var separation = new LinearGradientBrush(Tint(accent, .02), Tint(accent, .02), 90);
            separation.GradientStops.Insert(1, new GradientStop(Tint(accent, .33), .47));
            separation.Freeze();
            year.Foreground = days.Foreground = greetingText.Foreground = Version2Ink;
            dayUnit.Foreground = dateStatus.Foreground = greetingDetail.Foreground = ColorBrush(accent);
            for (int i = 0; i < time.Length; i++)
            {
                var cell = (Border)clock.Children[i];
                cell.Background = null;
                cell.BorderBrush = separation;
                time[i].Foreground = Version2Ink;
                clockUnits[i].Foreground = ColorBrush(PanelPage.Blend(accent, ReadColor("#F0ECE4"), .48));
            }
            foreach (Button button in controls.Children) ApplyVersion2Button(button);
        }

        private static Brush SatinTrim(Color baseColor, Color accent, double light, double shade)
        {
            var finish = new LinearGradientBrush(PanelPage.Blend(baseColor, accent, light),
                PanelPage.Blend(baseColor, accent, shade), new Point(.1, 0), new Point(.83, 1));
            finish.GradientStops.Insert(1, new GradientStop(PanelPage.Blend(baseColor, accent, light * .68), .49));
            BrightenWidgetGradient(finish);
            finish.Freeze();
            return finish;
        }
    }
}
