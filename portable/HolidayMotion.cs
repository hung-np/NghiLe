using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace NghiLe
{
    internal static class HolidayMotion
    {
        private const double FullTurn = 2 * Math.PI;
        private delegate void Choreography(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small);

        private sealed class Cue
        {
            internal readonly Brush Glow;
            internal readonly Brush Glass;
            internal readonly Brush Sheen;
            internal readonly Pen Rim;
            internal readonly Pen Stroke;
            internal readonly Choreography Draw;

            internal Cue(string glow, string ink, Choreography draw)
            {
                var color = (Color)ColorConverter.ConvertFromString(glow);
                var metal = (Color)ColorConverter.ConvertFromString(ink);
                Glow = Freeze(new RadialGradientBrush(Color.FromArgb(214, color.R, color.G, color.B),
                    Color.FromArgb(0, color.R, color.G, color.B)));
                Glass = Freeze(new LinearGradientBrush(Color.FromArgb(146, (byte)(color.R * .75),
                    (byte)(color.G * .70), (byte)(color.B * .73)), Color.FromArgb(231, 23, 16, 24), 67));
                var clear = Color.FromArgb(0, metal.R, metal.G, metal.B);
                var reflections = new LinearGradientBrush(clear, clear, 0);
                reflections.GradientStops.Insert(1, new GradientStop(Color.FromArgb(136, metal.R, metal.G, metal.B), .54));
                Sheen = Freeze(reflections);
                Rim = Freeze(new Pen(new SolidColorBrush(Color.FromArgb(126, metal.R, metal.G, metal.B)), .75));
                Stroke = Freeze(new Pen(new SolidColorBrush(metal), 1.45)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round
                });
                Draw = draw;
            }
        }

        private static readonly Brush OccasionGlow = Freeze(new RadialGradientBrush(
            Color.FromArgb(220, 255, 177, 79), Color.FromArgb(0, 255, 177, 79)));
        private static readonly Brush WarmGlint = Freeze(new RadialGradientBrush(
            Color.FromArgb(190, 255, 226, 168), Color.FromArgb(0, 255, 226, 168)));
        private static readonly Brush StageBeam = Freeze(new LinearGradientBrush(
            Color.FromArgb(208, 255, 220, 153), Color.FromArgb(0, 255, 220, 153),
            new Point(.5, 1), new Point(.5, 0)));
        private static readonly Pen OccasionRim = Freeze(new Pen(new SolidColorBrush(Color.FromRgb(255, 216, 146)), 1.25)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        });
        private static readonly Geometry Gleam = Freeze(Geometry.Parse("M0,-1 Q.17,-.18 .80,0 Q.17,.19 0,1 Q-.17,.19 -.80,0 Q-.17,-.18 0,-1 Z"));
        private static readonly Geometry Petal = Freeze(Geometry.Parse(
            "M0,1 C-.75,.47 -1.03,-.19 -.71,-.67 C-.50,-.97 -.12,-.96 0,-.68 C.12,-.96 .50,-.97 .71,-.67 C1.03,-.19 .75,.47 0,1 Z"));
        private static readonly Geometry Foil = Freeze(Geometry.Parse("M-.73,-.62 L.52,-.85 .83,.37 -.39,.83 Z"));
        private static readonly Geometry Crystal = Freeze(Geometry.Parse("M0,-1 L.23,-.31 .86,-.50 .46,0 .86,.50 .23,.31 0,1 -.23,.31 -.86,.50 -.46,0 -.86,-.50 -.23,-.31 Z"));
        private static readonly Cue Apricot = new Cue("#8AF7A640", "#FFE5A0", BlossomTrail);
        private static readonly Dictionary<HolidayTheme, Cue> Cues = new Dictionary<HolidayTheme, Cue>
        {
            { HolidayTheme.NewYear, new Cue("#8A5975EC", "#FDE4AD", FireworkTrails) },
            { HolidayTheme.LunarNewYear, new Cue("#8ACC658E", "#FFD2D8", BlossomTrail) },
            { HolidayTheme.HungKings, new Cue("#86D88A45", "#FFDB94", BronzeGlints) },
            { HolidayTheme.Reunification, new Cue("#79DDA75E", "#F0D99C", PalaceSunrise) },
            { HolidayTheme.LabourDay, new Cue("#788D7BE8", "#FAD798", ClockworkSparks) },
            { HolidayTheme.NationalDay, new Cue("#86D97153", "#FFDD97", SilkHighlight) },
            { HolidayTheme.VietnamCultureDay, new Cue("#703ED7BB", "#F4D6A1", StageLights) },
            { HolidayTheme.MidAutumn, new Cue("#85867DE9", "#FDE3BC", MoonHalo) },
            { HolidayTheme.Christmas, new Cue("#7B65C9CE", "#DFF9FD", Snowfall) },
            { HolidayTheme.Birthday, new Cue("#8AF08269", "#FFE2A2", BirthdayRibbons) },
            { HolidayTheme.PersonalDay, new Cue("#83BA79D8", "#EFD8FF", AnniversaryRibbon) }
        };

        private static Cue CueFor(HolidayTheme theme, bool apricot)
        {
            return theme == HolidayTheme.LunarNewYear && apricot ? Apricot : Cues[theme];
        }

        internal static void DrawBehind(DrawingContext art, HolidayTheme theme, bool apricot, Rect bounds,
            double phase, bool moving, bool fillArtworkWell = false, double stageLight = 0)
        {
            var cue = CueFor(theme, apricot);
            var panel = fillArtworkWell ? bounds : Around(bounds, .50, .49, .475, .455);
            double radius = fillArtworkWell ? 9 : bounds.Height * .20;
            art.PushClip(new RectangleGeometry(panel, radius, radius));
            art.DrawRectangle(cue.Glass, null, panel);

            // The light turns at each end of its path, so the next sweep starts at the same position.
            double travel = moving ? Wave(phase * 2 + .27) : .52;
            double x = .16 + .68 * travel;
            art.DrawEllipse(cue.Glow, null, At(bounds, x, .33), bounds.Width * .44, bounds.Height * .65);
            if (fillArtworkWell)
                DrawRoomLight(art, bounds, cue, phase, moving);
            if (stageLight > 0)
            {
                art.PushOpacity(stageLight * (moving ? .88 + .12 * Wave(phase) : .96));
                art.DrawEllipse(OccasionGlow, null, At(bounds, .54, .63), bounds.Width * .49, bounds.Height * .61);
                art.Pop();
            }
            if (moving)
            {
                var band = Around(bounds, x, .46, .16, .69);
                art.PushOpacity(.22 + 1.04 * travel * (1 - travel));
                art.PushTransform(new SkewTransform(-23, 0, band.X, band.Y + band.Height / 2));
                art.DrawRectangle(cue.Sheen, null, band);
                art.Pop();
                art.Pop();
            }
            art.Pop();

            if (!fillArtworkWell) art.DrawRoundedRectangle(null, cue.Rim, panel, radius, radius);
            var lip = Around(bounds, .50, .64, .458, .285);
            var rimGlint = new Rect(lip.Left, panel.Top + bounds.Height * .027, lip.Width, bounds.Height * .015);
            art.DrawRectangle(cue.Sheen, null, rimGlint);
            if (moving && !fillArtworkWell)
            {
                var foot = Around(bounds, .50, .795, .43, .111);
                double start = -.08 + Wave(phase) * 2.52;
                Arc(art, foot, start, 1.06, cue.Stroke, .63);
                Stamp(art, Gleam, cue.Stroke.Brush, EllipsePoint(foot, start + 1.06), bounds.Height * .046, 0, .89);
            }
        }

        private static void DrawRoomLight(DrawingContext art, Rect bounds, Cue cue, double phase, bool moving)
        {
            double reflection = moving ? Wave(phase + .22) : .46;
            // A broad backlight and a shallow reflection sit behind the model.
            art.PushOpacity(.26);
            art.DrawEllipse(cue.Glow, null, At(bounds, .51, .42), bounds.Width * .50, bounds.Height * .49);
            art.Pop();
            art.PushOpacity(.22 + .11 * reflection);
            art.DrawEllipse(cue.Glow, null, At(bounds, .38 + .24 * reflection, .88),
                bounds.Width * .49, bounds.Height * .20);
            art.Pop();

            var floorLight = Around(bounds, .50, .87, .42, .10);
            Arc(art, floorLight, .27, 2.58, cue.Rim, .30 + .15 * reflection);
            if (bounds.Width >= 130)
                Arc(art, Around(bounds, .50, .88, .46, .13), .35, 2.45, cue.Rim, .18);
        }

        internal static void DrawStageAccents(DrawingContext art, Rect bounds, double light, double phase, bool moving)
        {
            var edge = Around(bounds, .50, .54, .435, .41);
            double shimmer = moving ? Wave(phase * 2) : .5;
            double near = Ease((light - .28) / .72);
            double holiday = Ease((light - .64) / .36);
            Arc(art, edge, 2.85, .86, OccasionRim, .40 * light);
            Arc(art, edge, -.45, .88, OccasionRim, near * (.45 + .20 * shimmer));

            Stamp(art, Gleam, OccasionRim.Brush, At(bounds, .13, .33), bounds.Height * .055,
                0, near * (.52 + .32 * shimmer));
            Stamp(art, Gleam, OccasionRim.Brush, At(bounds, .87, .27), bounds.Height * .075,
                0, holiday * (.68 + .28 * (1 - shimmer)));
            Stamp(art, Gleam, OccasionRim.Brush, At(bounds, .79, .15), bounds.Height * .042,
                0, holiday * (.40 + .36 * shimmer));
        }

        internal static MatrixTransform ArtworkPose(Rect bounds, double phase, bool fitted)
        {
            double angle = phase * FullTurn;
            var anchor = At(bounds, .50, .80);
            double zoom = .96 + (fitted ? .04 : .115) * Wave(phase + .08);
            var pose = Matrix.Identity;
            pose.ScaleAt(zoom, zoom, anchor.X, anchor.Y);
            pose.Translate(bounds.Width * (fitted ? .024 : .051) * Math.Sin(angle), fitted ? 0 : -bounds.Height * .040 * Wave(phase));
            return new MatrixTransform(pose);
        }

        internal static void DrawForeground(DrawingContext art, HolidayTheme theme, bool apricot, Rect bounds, double phase, bool small)
        {
            var cue = CueFor(theme, apricot);
            cue.Draw(art, bounds, phase, cue.Stroke, small);
        }

        internal static double Wave(double phase)
        {
            return (1 - Math.Cos(phase * FullTurn)) * .5;
        }

        internal static double Ease(double amount)
        {
            double t = Math.Max(0, Math.Min(1, amount));
            return t * t * (3 - 2 * t);
        }

        internal static double IndexGear(double phase)
        {
            double step = phase * 4;
            double teeth = Math.Floor(step);
            return -90 * (teeth + Ease((step - teeth - .19) / .66));
        }

        private static void FireworkTrails(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            for (int burst = 0; burst < 2; burst++)
            {
                double t = (phase + (burst == 0 ? .88 : .43)) % 1;
                if (t > .40) continue;
                double progress = t / .40;
                var center = At(bounds, burst == 0 ? .30 : .68, burst == 0 ? .29 : .23);
                double radius = bounds.Height * (.035 + .24 * Ease(progress * 1.8));
                double strength = Ease(progress * 7) * (1 - Ease((progress - .25) / .75));
                var orbit = new Rect(center.X - radius, center.Y - radius, radius * 2, radius * 2);
                int count = small ? 6 : 9;
                for (int i = 0; i < count; i++)
                {
                    double angle = i * FullTurn / count + burst;
                    var tip = EllipsePoint(orbit, angle);
                    tip.Y += bounds.Height * .13 * progress * progress;
                    var tail = tip + (center - tip) * (.18 + .19 * (1 - progress));
                    Ray(art, tail, tip, stroke, strength * (i % 3 == 0 ? .64 : .36));
                    if (i % 3 == 0)
                        Stamp(art, Gleam, stroke.Brush, tip, bounds.Height * .025, 0, strength * .74);
                }
            }
        }

        private static void BlossomTrail(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            int count = small ? 5 : 9;
            for (int i = 0; i < count; i++)
            {
                double t = (phase * (i % 3 == 0 ? 2 : 1) + i * .237 + .09) % 1;
                double side = i % 2 == 0 ? -1 : 1;
                double sway = Math.Sin(t * FullTurn + i);
                double x = .5 + side * (.35 - .21 * t) + .058 * sway;
                double y = .15 + .68 * t + (i % 3) * .035;
                double size = bounds.Height * (.022 + .009 * (i % 3));
                Stamp(art, Petal, stroke.Brush, At(bounds, x, y), size,
                    i * 39 + t * 164, Math.Sin(t * Math.PI) * (.47 + .14 * (i % 3)));
            }
        }

        private static void BronzeGlints(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            double reflection = Wave(phase);
            var position = At(bounds, .29 + reflection * .27, .36 + reflection * .12);
            double strength = .18 + .47 * Math.Sin(reflection * Math.PI);
            art.PushOpacity(strength);
            art.DrawEllipse(WarmGlint, null, position, bounds.Width * .12, bounds.Height * .16);
            art.Pop();
            Stamp(art, Gleam, stroke.Brush, position, bounds.Height * .044, -15, strength);
            if (!small)
                Stamp(art, Gleam, stroke.Brush, At(bounds, .65, .30), bounds.Height * .026, 0,
                    .40 * Wave(phase + .35));
        }

        private static void PalaceSunrise(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            double dawn = Wave(phase + .14);
            var sweep = At(bounds, .23 + dawn * .48, .42);
            art.PushOpacity(.22 + .26 * dawn);
            art.DrawEllipse(WarmGlint, null, sweep, bounds.Width * .15, bounds.Height * .28);
            art.Pop();
            Stamp(art, Gleam, stroke.Brush, sweep, bounds.Height * .031, 0, .40 + .34 * dawn);
            if (!small)
                Ray(art, At(bounds, .46 - dawn * .033, .81), At(bounds, .54 + dawn * .056, .81),
                    stroke, .34 * Wave(phase * 2 + .24));
        }

        private static void ClockworkSparks(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            double step = phase * 4;
            double strike = Ease((step - Math.Floor(step) - .20) / .68);
            if (strike <= 0 || strike >= 1) return;
            double intensity = Math.Sin(Math.PI * strike);

            var center = At(bounds, .46, .35);
            int count = small ? 3 : 5;
            for (int i = 0; i < count; i++)
            {
                double angle = -1.3 + i * .40;
                var direction = new Vector(Math.Cos(angle), Math.Sin(angle));
                double distance = bounds.Height * (.036 + strike * (.092 + i % 3 * .041));
                var tip = center + direction * distance;
                var tail = tip - direction * (bounds.Height * .046);
                Ray(art, tail, tip, stroke, intensity * (.48 + .19 * (i % 2)));
            }
            Stamp(art, Gleam, stroke.Brush, center, bounds.Height * .057, 0, intensity * .78);
        }

        private static void SilkHighlight(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            double pulse = Wave(phase + .13);
            var onSilk = At(bounds, .21 + pulse * .31, .27 - .048 * pulse);
            art.PushOpacity(.34 + .22 * pulse);
            art.DrawEllipse(WarmGlint, null, onSilk, bounds.Width * .14, bounds.Height * .15);
            art.Pop();
            Stamp(art, Gleam, stroke.Brush, At(bounds, .20, .15), bounds.Height * .041, 0,
                .55 * Wave(phase + .40));
            if (!small)
                Ray(art, At(bounds, .59, .82), At(bounds, .80, .82), stroke, .26 * Wave(phase + .52));
        }

        private static void StageLights(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            for (int i = 0; i < 2; i++)
            {
                double spot = Wave(phase + i * .36);
                double foot = i == 0 ? .25 : .76;
                double aim = foot + (i == 0 ? 1 : -1) * (.12 + .19 * spot);
                double halfWidth = small ? .043 : .057;
                var beam = new StreamGeometry();
                using (var path = beam.Open())
                {
                    path.BeginFigure(At(bounds, foot - .020, .79), true, true);
                    path.LineTo(At(bounds, aim - halfWidth, .11), false, false);
                    path.LineTo(At(bounds, aim + halfWidth, .11), false, false);
                    path.LineTo(At(bounds, foot + .020, .79), false, false);
                }
                art.PushOpacity(.21 + .29 * spot);
                art.DrawGeometry(StageBeam, null, beam);
                art.Pop();
                Stamp(art, Gleam, stroke.Brush, At(bounds, foot, .77),
                    bounds.Height * .026, 0, .32 + .30 * spot);
            }
        }

        private static void MoonHalo(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            double pulse = Wave(phase);
            var halo = Around(bounds, .68, .34, .154 + pulse * .019, .249 + pulse * .025);
            double turn = -2.83 + .75 * pulse;
            Arc(art, halo, turn, 1.64, stroke, .29 + .26 * pulse);
            Stamp(art, Gleam, stroke.Brush, EllipsePoint(halo, turn + 1.64),
                bounds.Height * (.029 + .018 * pulse), 0, .57 + .30 * pulse);

            for (int i = 0; i < (small ? 2 : 4); i++)
            {
                double shimmer = Wave(phase * 2 + i * .28);
                double x = .66 + .065 * Math.Sin(phase * FullTurn + i * 1.5);
                double y = .71 + i * .048;
                var ripple = Around(bounds, x, y, .026 + .013 * i, .013 + i * .002);
                var from = new Point(ripple.Left, ripple.Top);
                var to = new Point(ripple.Right, ripple.Bottom);
                Ray(art, from, to, stroke, shimmer * .39);
            }
        }

        private static void Snowfall(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            int count = small ? 6 : 10;
            for (int i = 0; i < count; i++)
            {
                bool near = i % 3 == 0;
                double t = (phase * (near ? 2 : 1) + i * .217 + .10) % 1;
                double x = .11 + .76 * i / (count - 1) + .041 * Math.Sin(t * FullTurn + i);
                double y = .09 + .78 * t;
                double size = bounds.Height * (near ? .028 : .012 + .005 * (i % 2));
                double opacity = Math.Sin(t * Math.PI) * (near ? .78 : .44);
                var point = At(bounds, x, y);
                if (near)
                    Stamp(art, Crystal, stroke.Brush, point, size, i * 23 + t * 92, opacity);
                else
                {
                    art.PushOpacity(opacity);
                    art.DrawEllipse(stroke.Brush, null, point, size, size);
                    art.Pop();
                }
            }

            double flash = Wave(phase + .17);
            Stamp(art, Gleam, stroke.Brush, At(bounds, .39 + .04 * flash, .42 - .07 * flash),
                bounds.Height * .052, 4, flash * flash * .76);
        }

        private static void BirthdayRibbons(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            for (int i = 0; i < (small ? 5 : 9); i++)
            {
                double t = (phase + i * .11) % 1;
                double side = i % 2 == 0 ? -1 : 1;
                double x = .5 + side * (.15 + .26 * Ease(t) + .025 * Math.Sin(t * FullTurn * 2));
                double y = .82 - .66 * Ease(t) + (i % 3) * .034;
                Stamp(art, i % 3 == 0 ? Gleam : Foil, stroke.Brush, At(bounds, x, y),
                    bounds.Height * (.047 + i % 3 * .016), side * (t * 250 + i * 15), Math.Sin(t * Math.PI) * .94);
            }
            double glint = Wave(phase * 2);
            Stamp(art, Gleam, stroke.Brush, At(bounds, .50, .31), bounds.Height * (.033 + .047 * glint), 0, .58 * glint);
        }

        private static void AnniversaryRibbon(DrawingContext art, Rect bounds, double phase, Pen stroke, bool small)
        {
            var oval = Around(bounds, .50, .52, .40, .26);
            double turn = phase * FullTurn;
            Arc(art, oval, turn, 2.85, stroke, .81);
            Arc(art, Around(bounds, .50, .48, .36, .28), Math.PI - turn, 1.89, stroke, .62);
            for (int i = 0; i < (small ? 2 : 4); i++)
            {
                double angle = turn * (i % 2 == 0 ? 1 : -1) + i * 1.5;
                Stamp(art, Gleam, stroke.Brush, EllipsePoint(oval, angle), bounds.Height * (.029 + .018 * (i % 2)),
                    0, .54 + .33 * Wave(phase + i * .23));
            }
        }

        private static Point At(Rect bounds, double x, double y)
        {
            return new Point(bounds.X + x * bounds.Width, bounds.Y + y * bounds.Height);
        }

        private static Rect Around(Rect bounds, double x, double y, double rx, double ry)
        {
            return new Rect(At(bounds, x - rx, y - ry), At(bounds, x + rx, y + ry));
        }

        private static Point EllipsePoint(Rect oval, double angle)
        {
            return At(oval, .5 + Math.Cos(angle) * .5, .5 + Math.Sin(angle) * .5);
        }

        private static void Arc(DrawingContext art, Rect oval, double start, double sweep, Pen stroke, double opacity)
        {
            if (opacity <= 0) return;
            var curve = new StreamGeometry();
            using (var path = curve.Open())
            {
                path.BeginFigure(EllipsePoint(oval, start), false, false);
                path.ArcTo(EllipsePoint(oval, start + sweep), new Size(oval.Width / 2, oval.Height / 2),
                    0, sweep > Math.PI, SweepDirection.Clockwise, true, false);
            }
            art.PushOpacity(opacity);
            art.DrawGeometry(null, stroke, curve);
            art.Pop();
        }

        private static void Ray(DrawingContext art, Point from, Point to, Pen stroke, double opacity)
        {
            art.PushOpacity(opacity);
            art.DrawLine(stroke, from, to);
            art.Pop();
        }

        private static void Stamp(DrawingContext art, Geometry shape, Brush ink, Point point,
            double size, double turn, double opacity)
        {
            var matrix = Matrix.Identity;
            matrix.Scale(size, size);
            matrix.Rotate(turn);
            matrix.Translate(point.X, point.Y);
            art.PushTransform(new MatrixTransform(matrix));
            art.PushOpacity(opacity);
            art.DrawGeometry(ink, null, shape);
            art.Pop();
            art.Pop();
        }

        private static T Freeze<T>(T drawing) where T : Freezable
        {
            drawing.Freeze();
            return drawing;
        }
    }
}
