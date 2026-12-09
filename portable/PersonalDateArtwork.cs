using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NghiLe
{
    internal sealed partial class HolidayScene
    {
        private static readonly Lazy<BitmapSource> BirthdayParty = new Lazy<BitmapSource>(() =>
        {
            using (var stream = typeof(HolidayScene).Assembly.GetManifestResourceStream("NghiLe.Birthday"))
            {
                var image = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                image.Freeze();
                return image;
            }
        });
        private static readonly Brush CandleGlow = Glow("#C8FFB35D", "#00FFB35D");
        private static readonly Brush PartyPink = Paint("#F3A2B7");
        private static readonly Brush PartyLilac = Paint("#C9ACED");
        private static readonly Lazy<DrawingGroup> SpecialDayGarland = DeferScene(DrawSpecialDayGarland);

        private void DrawPersonalArtwork(DrawingContext drawing, bool birthday, double phase)
        {
            bool wideWidget = horizontal && !preview;
            double width = preview ? Math.Min(ActualWidth - 14, (ActualHeight - 14) * 2.08) :
                wideWidget ? 110 : pinsVisible ? (celebrating ? 158 : compact ? 128 : 138) :
                compact && !celebrating ? 150 : celebrating ? 182 : 174;
            if (width <= 0) return;
            double x = wideWidget ? 7 : (ActualWidth - width) / 2;
            double y = preview ? (ActualHeight - width / 2.08) / 2 : celebrating && !wideWidget ? 16 : 6;
            const double aspect = 2.08;
            var art = editorialArtwork.IsEmpty ? new Rect(x, y, width, width / aspect) :
                FillArtwork(editorialArtwork, aspect);
            width = art.Width;
            x = art.X;
            y = art.Y;
            var occasion = birthday ? HolidayTheme.Birthday : HolidayTheme.PersonalDay;
            bool animateVersion2 = moving && motionV2;
            if (motionV2 && editorialArtwork.IsEmpty)
                HolidayMotion.DrawBehind(drawing, occasion, false, art, phase, animateVersion2);
            if (animateVersion2)
            {
                drawing.PushClip(new RectangleGeometry(art));
                drawing.PushTransform(HolidayMotion.ArtworkPose(art, phase, !editorialArtwork.IsEmpty));
            }

            if (birthday)
            {
                var flame = new Point(art.X + art.Width * .498, art.Y + art.Height * .33);
                double pulse = moving && !motionV2
                    ? .58 + .19 * Math.Sin(phase * 26 * Math.PI) + .12 * Math.Sin(phase * 42 * Math.PI)
                    : .54;
                drawing.PushOpacity(pulse);
                drawing.DrawEllipse(CandleGlow, null, flame, art.Width * .34, art.Height * .53);
                drawing.Pop();
                drawing.DrawImage(BirthdayParty.Value, art);
                drawing.PushOpacity(.42 * pulse);
                drawing.DrawEllipse(CandleGlow, null, new Point(flame.X, flame.Y + art.Height * .29),
                    art.Width * .20, art.Height * .20);
                drawing.Pop();
                drawing.PushOpacity(.38 * pulse);
                drawing.DrawEllipse(CandleGlow, null, flame, art.Width * .09, art.Height * .19);
                drawing.Pop();
            }
            else
            {
                double reveal = animateVersion2 ? 1 : Math.Min(1, EntranceSeconds / .78);
                double edge = art.Width * (.12 + .88 * reveal);
                drawing.PushClip(new RectangleGeometry(new Rect(art.X + (art.Width - edge) / 2, art.Y, edge, art.Height)));
                drawing.PushTransform(new TranslateTransform(x, y));
                drawing.PushTransform(new ScaleTransform(width / 166, width / 166));
                drawing.DrawDrawing(SpecialDayGarland.Value);
                drawing.Pop();
                drawing.Pop();
                drawing.Pop();
            }

            double partyTime = EntranceSeconds;
            if (animateVersion2)
            {
                drawing.Pop();
                drawing.Pop();
                HolidayMotion.DrawForeground(drawing, occasion, false, art, phase, wideWidget || compact);
            }
            else if (birthday && moving && partyTime < 1.75)
                DrawPartyConfetti(drawing, art, partyTime, wideWidget || compact);
        }

        private static void DrawPartyConfetti(DrawingContext drawing, Rect art, double elapsed, bool small)
        {
            int count = small ? 8 : 14;
            drawing.PushClip(new RectangleGeometry(art));
            for (int i = 0; i < count; i++)
            {
                double progress = (elapsed - .30 - i % 5 * .052) / 1.14;
                if (progress <= 0 || progress >= 1) continue;
                double opacity = .88 * Math.Min(1, progress * 11) * Math.Min(1, (1 - progress) * 3);
                double drift = progress * (.18 + i % 5 * .065);
                double position = i % 2 == 0 ? .07 + drift : .93 - drift;
                var point = new Point(art.X + art.Width * position,
                    art.Y + art.Height * (.59 - progress * (1.65 + i % 4 * .11) + 2.04 * progress * progress));
                var brush = i % 3 == 0 ? GoldSpark : i % 3 == 1 ? PartyPink : PartyLilac;
                drawing.PushOpacity(opacity);
                drawing.PushTransform(new RotateTransform(i * 34 + progress * 180, point.X, point.Y));
                drawing.DrawRoundedRectangle(brush, null, new Rect(point.X - 1.2, point.Y - 1.7, 2.4, 3.4), .55, .55);
                drawing.Pop();
                drawing.Pop();
            }
            drawing.Pop();
        }

        private static void DrawSpecialDayGarland(DrawingContext drawing)
        {
            drawing.DrawEllipse(Glow("#7ABB83DE", "#00BB83DE"), null, new Point(83, 43), 58, 36);
            drawing.DrawGeometry(null, new Pen(GoldSpark, 1.25), Geometry.Parse("M8,10 Q83,50 158,10"));
            Path(drawing, "#DF94B2", "M19,15 L38,22 26,36 Z M67,28 L86,29 77,47 Z M121,23 L139,17 134,37 Z");
            Path(drawing, "#F5CA84", "M44,24 L62,27 51,44 Z M93,29 L114,26 106,46 Z");
            DrawStar(drawing, new Point(83, 61), 13, AmberLight, null);
            DrawStar(drawing, new Point(46, 60), 6, PartyLilac, null);
            DrawStar(drawing, new Point(124, 55), 7, GoldSpark, null);
            DrawStar(drawing, new Point(21, 51), 3.5, GoldSpark, null);
            DrawStar(drawing, new Point(146, 48), 3, PartyPink, null);
            DrawStar(drawing, new Point(107, 69), 3.5, PartyPink, null);
        }
    }
}
