using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace NghiLe
{
    internal class PanelPage : Grid
    {
        private static readonly ConditionalWeakTable<DependencyObject, SolidColorBrush> LiveColors =
            new ConditionalWeakTable<DependencyObject, SolidColorBrush>();

        internal static ResourceDictionary LoadTheme()
        {
            using (var stream = typeof(PanelPage).Assembly.GetManifestResourceStream("NghiLe.PanelTheme"))
                return (ResourceDictionary)XamlReader.Load(stream);
        }

        internal static void ApplyPalette(ResourceDictionary theme, Color light, Color middle, Color dark, Color ink, Color accent,
            Color reflection, Color shade)
        {
            // Keep the brush instances used by code-built controls so open pages repaint in place.
            SetColor(theme, "PanelCanvas", dark);
            SetColor(theme, "PanelRail", Blend(dark, middle, .26));
            SetColor(theme, "PanelInset", Blend(dark, middle, .38));
            SetColor(theme, "PanelInk", ink);
            SetColor(theme, "PanelMuted", Blend(dark, ink, .75));
            SetColor(theme, "PanelLine", Blend(dark, accent, .57));
            SetColor(theme, "PanelDivider", Blend(dark, accent, .24));
            SetColor(theme, "PanelField", Blend(dark, middle, .65));
            SetColor(theme, "PanelHot", Blend(dark, light, .58));
            SetColor(theme, "PanelSelected", Blend(dark, light, .82));
            SetColor(theme, "PanelGold", accent);
            SetColor(theme, "PanelOnGold", dark);
            SetColor(theme, "PanelDatePaper", Blend(accent, Colors.White, .27));

            var header = (LinearGradientBrush)theme["PanelCalendar"];
            if (header.IsFrozen) header = header.Clone();
            SetLiveColor(header.GradientStops[0], GradientStop.ColorProperty, Blend(Blend(dark, shade, .20), middle, .55));
            SetLiveColor(header.GradientStops[1], GradientStop.ColorProperty, Blend(middle, shade, .18));
            SetLiveColor(header.GradientStops[2], GradientStop.ColorProperty, Blend(light, reflection, .18));
            if (!ReferenceEquals(theme["PanelCalendar"], header)) theme["PanelCalendar"] = header;

            var glow = (RadialGradientBrush)theme["PanelCalendarGlow"];
            if (glow.IsFrozen) glow = glow.Clone();
            SetLiveColor(glow.GradientStops[0], GradientStop.ColorProperty, Color.FromArgb(62, reflection.R, reflection.G, reflection.B));
            SetLiveColor(glow.GradientStops[1], GradientStop.ColorProperty, Color.FromArgb(0, reflection.R, reflection.G, reflection.B));
            if (!ReferenceEquals(theme["PanelCalendarGlow"], glow)) theme["PanelCalendarGlow"] = glow;
        }

        private static void SetColor(ResourceDictionary theme, string key, Color color)
        {
            var brush = (SolidColorBrush)theme[key];
            if (brush.IsFrozen) brush = new SolidColorBrush();
            SetLiveColor(brush, SolidColorBrush.ColorProperty, color);
            if (!ReferenceEquals(theme[key], brush)) theme[key] = brush;
        }

        // The binding prevents WPF from freezing a displayed brush. Keep its source alive with the brush.
        private static void SetLiveColor(DependencyObject target, DependencyProperty property, Color color)
        {
            SolidColorBrush source;
            if (LiveColors.TryGetValue(target, out source))
            {
                source.Color = color;
                return;
            }

            source = new SolidColorBrush(color);
            LiveColors.Add(target, source);
            BindingOperations.SetBinding(target, property, new Binding("Color")
            {
                Source = source, Mode = BindingMode.OneWay
            });
        }

        internal static Color Blend(Color from, Color to, double amount)
        {
            return Color.FromRgb(
                (byte)System.Math.Round(from.R + (to.R - from.R) * amount),
                (byte)System.Math.Round(from.G + (to.G - from.G) * amount),
                (byte)System.Math.Round(from.B + (to.B - from.B) * amount));
        }

        internal PanelPage(string title, ResourceDictionary theme)
        {
            Resources.MergedDictionaries.Add(theme);
            TextElement.SetForeground(this, (Brush)FindResource("PanelInk"));
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            UseLayoutRounding = true;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Children.Add(SectionHeading(title, this, 0));
        }

        internal void SetContent(UIElement body, FrameworkElement footer)
        {
            SetRow(body, 1);
            Children.Add(body);
            footer.Margin = new Thickness(0, 8, 0, 0);
            SetRow(footer, 2);
            Children.Add(footer);
        }

        internal static ScrollViewer Scroll(UIElement content)
        {
            return new ScrollViewer { Content = content, Focusable = false, PanningMode = PanningMode.VerticalOnly,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        }

        internal static DockPanel SectionHeading(string title, FrameworkElement resources, double topMargin)
        {
            var heading = new DockPanel { Margin = new Thickness(0, topMargin, 0, 10) };
            var label = new TextBlock { Text = title, FontSize = 21, FontFamily = Widget.DisplayFont,
                Foreground = (Brush)resources.FindResource("PanelInk"), Margin = new Thickness(0, 0, 14, 0) };
            System.Windows.Automation.AutomationProperties.SetHeadingLevel(label, System.Windows.Automation.AutomationHeadingLevel.Level2);
            heading.Children.Add(label);
            heading.Children.Add(new Border { Height = 1, VerticalAlignment = VerticalAlignment.Center,
                Background = (Brush)resources.FindResource("PanelDivider") });
            return heading;
        }
    }
}
