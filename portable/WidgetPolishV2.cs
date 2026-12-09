using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace NghiLe
{
    internal sealed partial class Widget
    {
        private static readonly ControlTemplate Version2ButtonTemplate = BuildVersion2ButtonTemplate();
        private static readonly DoubleAnimation ClockFadeIn = ClockAnimation(.15, 1);
        private static readonly DoubleAnimation ClockDownToRest = ClockAnimation(4, 0);
        private static readonly DoubleAnimation ClockSlideOut = ClockAnimation(0, -4);
        private bool? controlsTarget;

        private Grid BuildClockDigits(int index)
        {
            var current = time[index];
            var previous = Label("", current.FontSize, true);
            previous.IsHitTestVisible = false;
            previous.Visibility = Visibility.Collapsed;
            previous.Opacity = 0;
            previous.SetBinding(TextBlock.FontSizeProperty, new Binding("FontSize") { Source = current });
            previous.SetBinding(TextBlock.FontFamilyProperty, new Binding("FontFamily") { Source = current });
            previous.SetBinding(TextBlock.FontWeightProperty, new Binding("FontWeight") { Source = current });
            previous.SetBinding(TextBlock.ForegroundProperty, new Binding("Foreground") { Source = current });
            previousClockNumbers[index] = previous;

            var digitRow = new Grid { ClipToBounds = true };
            digitRow.Children.Add(previous);
            digitRow.Children.Add(current);
            return digitRow;
        }

        private void SetClockNumber(int index, string value, bool animate)
        {
            var current = time[index];
            if (current.Text == value) return;
            var last = current.Text;
            current.Text = value;
            if (!animate || last.Length != 2)
            {
                ResetClockDigit(index);
                return;
            }

            var previous = previousClockNumbers[index];
            previous.Text = last;
            previous.Visibility = Visibility.Visible;
            var enter = new TranslateTransform();
            var exit = new TranslateTransform();
            current.RenderTransform = enter;
            previous.RenderTransform = exit;
            current.BeginAnimation(OpacityProperty, ClockFadeIn);
            enter.BeginAnimation(TranslateTransform.YProperty, ClockDownToRest);
            exit.BeginAnimation(TranslateTransform.YProperty, ClockSlideOut);

            var fade = CounterTransition(1, 0);
            fade.Completed += (s, e) =>
            {
                if (previous.RenderTransform == exit) ResetClockDigit(index);
            };
            previous.BeginAnimation(OpacityProperty, fade);
        }

        private static DoubleAnimation ClockAnimation(double from, double to)
        {
            var animation = CounterTransition(from, to);
            animation.Freeze();
            return animation;
        }

        private static DoubleAnimation CounterTransition(double from, double to)
        {
            var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(170))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            Timeline.SetDesiredFrameRate(animation, HolidayScene.Version2FramesPerSecond);
            return animation;
        }

        private void ResetClockDigit(int index)
        {
            var previous = previousClockNumbers[index];
            if (previous.Visibility == Visibility.Collapsed) return;
            previous.Visibility = Visibility.Collapsed;
            ClearLabelMotion(previous);
            ClearLabelMotion(time[index]);
        }

        private void ClearClockMotion()
        {
            for (int i = 0; i < time.Length; i++) ResetClockDigit(i);
        }

        private void SetControlVisibility(bool show)
        {
            controls.IsHitTestVisible = !config.MotionV2 || show;
            var opacity = show ? 1.0 : 0.0;
            if (!config.MotionV2 || !WidgetPower.CanAnimate(config, onBattery, IsVisible))
            {
                controls.BeginAnimation(OpacityProperty, null);
                controls.Opacity = opacity;
                controlsTarget = show;
                return;
            }
            if (controlsTarget == show) return;
            controlsTarget = show;
            double previous = controls.Opacity;
            controls.BeginAnimation(OpacityProperty, null);
            controls.Opacity = opacity;
            if (Math.Abs(previous - opacity) < .01) return;

            var fade = new DoubleAnimation(previous, opacity, TimeSpan.FromMilliseconds(show ? 145 : 205))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            Timeline.SetDesiredFrameRate(fade, HolidayScene.Version2FramesPerSecond);
            controls.BeginAnimation(OpacityProperty, fade);
        }

        private void ApplyVersion2Button(Button button)
        {
            var paint = PanelPage.Blend(Version2Slate, currentPalette.Reading, .25);
            button.Template = Version2ButtonTemplate;
            button.Background = ColorBrush(paint);
            button.BorderBrush = ColorBrush(PanelPage.Blend(paint, currentPalette.Accent, .29));
            button.Foreground = Version2Ink;
        }

        private static ControlTemplate BuildVersion2ButtonTemplate()
        {
            var chrome = new FrameworkElementFactory(typeof(Border), "Chrome");
            chrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            chrome.SetBinding(Border.BackgroundProperty, new Binding("Background") { RelativeSource = RelativeSource.TemplatedParent });
            chrome.SetBinding(Border.BorderBrushProperty, new Binding("BorderBrush") { RelativeSource = RelativeSource.TemplatedParent });
            chrome.SetBinding(Border.BorderThicknessProperty,
                new Binding("BorderThickness") { RelativeSource = RelativeSource.TemplatedParent });
            var layers = new FrameworkElementFactory(typeof(Grid));
            chrome.AppendChild(layers);

            var hover = new FrameworkElementFactory(typeof(Border), "Hover");
            hover.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            hover.SetValue(Border.BackgroundProperty, ColorBrush("#32EDCCAC"));
            hover.SetValue(Border.OpacityProperty, 0.0);
            layers.AppendChild(hover);

            var label = new FrameworkElementFactory(typeof(ContentPresenter));
            label.SetBinding(FrameworkElement.MarginProperty, new Binding("Padding") { RelativeSource = RelativeSource.TemplatedParent });
            label.SetBinding(FrameworkElement.HorizontalAlignmentProperty,
                new Binding("HorizontalContentAlignment") { RelativeSource = RelativeSource.TemplatedParent });
            label.SetBinding(FrameworkElement.VerticalAlignmentProperty,
                new Binding("VerticalContentAlignment") { RelativeSource = RelativeSource.TemplatedParent });
            label.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
            layers.AppendChild(label);

            var template = new ControlTemplate(typeof(Button)) { VisualTree = chrome };
            var over = new Trigger { Property = IsMouseOverProperty, Value = true };
            over.Setters.Add(new Setter(OpacityProperty, 1.0, "Hover"));
            template.Triggers.Add(over);
            var focused = new Trigger { Property = IsKeyboardFocusedProperty, Value = true };
            focused.Setters.Add(new Setter(Border.BorderBrushProperty, Version2Ink, "Chrome"));
            template.Triggers.Add(focused);
            var press = new Trigger { Property = Button.IsPressedProperty, Value = true };
            press.Setters.Add(new Setter(OpacityProperty, .55, "Chrome"));
            template.Triggers.Add(press);
            return template;
        }
    }
}
