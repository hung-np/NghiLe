using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace NghiLe
{
    internal static partial class HolidayDiorama
    {
        private static void BuildSpringGate(Rig rig, bool apricot)
        {
            var scene = rig.Model;
            ContactShadow(scene, new Point3D(0, .237, .03), 3.75, 1.48);
            for (int step = 0; step < 3; step++)
            {
                double width = 2.53 - step * .22;
                double depth = .93 - step * .21;
                var center = new Point3D(0, .255 + step * .045, .30 - step * .12);
                Box(scene, step == 1 ? "#B27B57" : "#B4856A", center, width, .05, depth);
                Box(scene, "#E3B781", center + new Vector3D(0, .027, depth / 2 - .043),
                    width - .12, .012, .026);
            }

            foreach (double x in new[] { -1.05, 1.05 })
            {
                Box(scene, "#7C4540", new Point3D(x, .375, -.21), .36, .21, .45);
                Box(scene, "#AB3944", new Point3D(x, 1.05, -.21), .22, 1.44, .29);
                Box(scene, "#F8B769", new Point3D(x, .84, -.058), .12, .68, .02);
                Box(scene, "#852635", new Point3D(x, .84, -.045), .080, .61, .021);
                for (int mark = 0; mark < 3; mark++)
                    Oval(scene, "#F8CB8C", new Point3D(x, .64 + mark * .19, -.022), .026, .026, .014, 0, Finish.Brass);
                Box(scene, "#C78A55", new Point3D(x, 1.59, -.21), .37, .10, .39);
            }

            Box(scene, "#982F44", new Point3D(0, 1.64, -.23), 2.54, .24, .40);
            Box(scene, "#EABE78", new Point3D(0, 1.60, -.018), 2.32, .033, .035);
            Box(scene, "#EABE78", new Point3D(0, 1.72, -.018), 2.32, .022, .035);
            Box(scene, "#922C3D", new Point3D(0, 1.66, .023), .65, .19, .076);
            Blossom(scene, new Point3D(0, 1.66, .074), .083, 2, apricot);
            SpringRoof(scene, apricot);
            GateLantern(rig, new Point3D(-.70, 1.59, .31), -.14, apricot ? "#C3492C" : "#A12B42");
            GateLantern(rig, new Point3D(.70, 1.59, .34), .22, apricot ? "#B7402F" : "#B63F4A");

            SpringBranch(rig, new Point3D(-1.68, .32, .42), -1, apricot);
            SpringBranch(rig, new Point3D(1.61, .28, .43), 1, apricot);
        }

        private static void SpringRoof(Model3DGroup scene, bool apricot)
        {
            const double ext = 1.48;
            var top = new MeshGeometry3D();
            const int panels = 14;
            for (int panel = 0; panel < panels; panel++)
            {
                double left = -ext + 2 * ext * panel / panels;
                double right = -ext + 2 * ext * (panel + 1) / panels;
                var frontLeft = Eave(left, .15);
                var frontRight = Eave(right, .15);
                var ridgeLeft = Ridge(left);
                var ridgeRight = Ridge(right);
                Quad(top, frontLeft, frontRight, ridgeRight, ridgeLeft);
                Quad(top, ridgeLeft, ridgeRight, Eave(right, -.64), Eave(left, -.64));
                Tube(scene, apricot ? "#78A082" : "#597C78", frontLeft, ridgeLeft, .022, .027, Finish.Lacquer);
                Tube(scene, "#D5A46F", frontLeft + new Vector3D(0, -.010, .011), frontRight + new Vector3D(0, -.010, .011),
                    .023, .022, Finish.Brass);
                Tube(scene, "#C48A5B", ridgeLeft, ridgeRight, .027, .027, Finish.Brass);
            }
            Model(scene, top, apricot ? "#37634D" : "#315056", Finish.Lacquer);

            foreach (double side in new[] { -1, 1 })
            {
                var tip = Eave(side * ext, .15);
                Tube(scene, "#DBA46D", tip, tip + new Vector3D(side * .10, .076, -.024), .035, .013, Finish.Brass);
            }
        }

        private static Point3D Eave(double x, double z)
        {
            return new Point3D(x, 1.75 + .15 * Math.Pow(Math.Abs(x) / 1.48, 4), z);
        }

        private static Point3D Ridge(double x)
        {
            return new Point3D(x, 2.01 + .036 * Math.Pow(Math.Abs(x) / 1.48, 4), -.25);
        }

        private static void GateLantern(Rig rig, Point3D hook, double offset, string color)
        {
            var lamp = new Model3DGroup();
            var foot = hook + new Vector3D(0, -.59, 0);
            var radius = new[] { .102, .180, .235, .251, .236, .185, .107 };
            var height = new[] { 0.0, .047, .127, .217, .307, .388, .433 };
            Lathe(lamp, color, foot, .84, radius, height, Finish.Lacquer);
            LightModel(rig, lamp, Shade("#C95B28"), phase => .15 + .23 * HolidayMotion.Wave(phase + offset));
            for (int rib = 0; rib < 10; rib++)
            {
                double angle = rib * Math.PI / 5;
                for (int ring = 1; ring < height.Length; ring++)
                {
                    var a = foot + new Vector3D(radius[ring - 1] * Math.Cos(angle), height[ring - 1], .84 * radius[ring - 1] * Math.Sin(angle));
                    var b = foot + new Vector3D(radius[ring] * Math.Cos(angle), height[ring], .84 * radius[ring] * Math.Sin(angle));
                    Tube(lamp, "#EDAD5E", a, b, .010, .010, Finish.Brass);
                }
            }
            Lathe(lamp, "#E9AE61", foot, .84, new[] { 0, .121, .114, 0 }, new[] { -.028, -.028, .022, .022 }, Finish.Brass);
            Lathe(lamp, "#E9AE61", foot, .84, new[] { 0, .117, .106, 0 }, new[] { .420, .420, .472, .472 }, Finish.Brass);
            Tube(lamp, "#E0B57E", hook, foot + new Vector3D(0, .465, 0), .011, .013);
            Tube(lamp, "#E7A151", foot, foot + new Vector3D(.018, -.16, 0), .011, .025);
            var tassel = foot + new Vector3D(.018, -.16, 0);
            Oval(lamp, "#E9AE61", tassel, .031, .018, .024, -6, Finish.Brass);
            for (int strand = -1; strand <= 1; strand++)
                Tube(lamp, strand == 0 ? "#EE9260" : "#CB4A30", tassel,
                    tassel + new Vector3D(.024 + strand * .025, -.110 + Math.Abs(strand) * .014, .013),
                    .011, .007, Finish.Lacquer);
            var swing = Pivot(lamp, new Vector3D(.17, 0, 1), hook);
            rig.Animate(phase => swing.Angle = 5 * Math.Sin((phase + offset) * 2 * Math.PI));
            rig.Model.Children.Add(lamp);
        }

        private static void SpringBranch(Rig rig, Point3D foot, int side, bool apricot)
        {
            var branch = new Model3DGroup();
            var fork = foot + new Vector3D(.15 * side, .65, -.02);
            var curve = foot + new Vector3D(.08 * side, 1.07, -.06);
            var crown = foot + new Vector3D(-.32 * side, 1.47, -.12);
            var tips = new[]
            {
                curve + new Vector3D(.21 * side, .32, .10),
                fork + new Vector3D(-.35 * side, .35, .08),
                fork + new Vector3D(.28 * side, .26, .01),
                crown + new Vector3D(-.16 * side, .07, -.02)
            };
            Tube(branch, "#905947", foot, fork, .047, .031);
            Tube(branch, "#AA7252", fork, curve, .036, .022);
            Tube(branch, "#AF7855", curve, crown, .024, .015);
            for (int i = 0; i < tips.Length; i++)
            {
                var origin = i == 0 ? curve : i == 3 ? crown : fork;
                Tube(branch, "#AB7053", origin, tips[i], .020, .010);
                Blossom(branch, tips[i] + new Vector3D(0, .025, .045), .135 + (i % 2) * .019, i + side, apricot);
                Blossom(branch, origin + (tips[i] - origin) * .59 + new Vector3D(.028, .055, .071),
                    .098, i + side + 2, apricot);
            }
            Blossom(branch, crown + new Vector3D(.05, .04, .072), .146, 3, apricot);
            string pot = apricot ? "#477163" : "#733E57";
            Lathe(rig.Model, pot, foot + new Vector3D(0, -.09, 0), .92,
                new[] { 0, .181, .217, .221, .153, 0 }, new[] { 0, 0, .085, .205, .302, .302 }, Finish.Lacquer);
            Lathe(rig.Model, "#DEAB72", foot + new Vector3D(0, -.09, 0), .92,
                new[] { .157, .160 }, new[] { .295, .311 }, Finish.Brass);
            var sway = Pivot(branch, new Vector3D(0, .15, 1), foot);
            rig.Animate(phase => sway.Angle = side * 2.7 * Math.Sin(phase * 2 * Math.PI));
            rig.Model.Children.Add(branch);
        }

        private static void BuildStarLantern(Rig rig)
        {
            var scene = rig.Model;
            Lathe(scene, "#314B73", new Point3D(.10, .237, .03), .52, new[] { 0, 1.91, 1.92, 0 },
                new[] { 0.0, 0, .024, .026 }, Finish.Lacquer);

            var moon = new Point3D(.83, 1.44, -.38);
            PearlMoon(rig, moon);

            var reflections = new Model3DGroup();
            for (int line = 0; line < 7; line++)
            {
                double length = .30 + line * .075;
                var center = new Point3D(.68 + (line % 2 == 0 ? -.06 : .08), .267, -.18 + line * .133);
                Oval(reflections, line % 3 == 0 ? "#E2C890" : line % 2 == 0 ? "#A5A5C3" : "#7F91B4",
                    center, length / 2, .012, .028, 0, Finish.Lacquer);
            }
            var ripple = new TranslateTransform3D();
            reflections.Transform = ripple;
            rig.Animate(phase => ripple.OffsetX = .08 * Math.Sin(phase * 2 * Math.PI));
            scene.Children.Add(reflections);

            var post = new Point3D(-1.70, .24, -.36);
            Tube(scene, "#956959", post, post + new Vector3D(.07, 1.63, 0), .043, .033);
            var hook = new Point3D(-.70, 2.02, .43);
            Tube(scene, "#C48B5F", post + new Vector3D(.07, 1.63, 0), hook, .039, .022, Finish.Brass);
            var lamp = new Model3DGroup();
            var centerOfStar = new Point3D(-.72, 1.09, .42);
            Tube(lamp, "#E3B66F", hook, centerOfStar + new Vector3D(0, .78, .11), .012, .012);

            var front = new Point3D[10];
            for (int i = 0; i < front.Length; i++)
            {
                double angle = Math.PI / 2 + i * Math.PI / 5;
                double r = i % 2 == 0 ? .78 : .36;
                front[i] = centerOfStar + new Vector3D(r * Math.Cos(angle), r * Math.Sin(angle), .095);
            }
            var crown = centerOfStar + new Vector3D(0, 0, .215);
            for (int i = 0; i < front.Length; i++)
            {
                var a = front[i];
                var b = front[(i + 1) % front.Length];
                var panel = new MeshGeometry3D();
                Quad(panel, crown, a, b, b);
                var offset = new Vector3D(0, 0, -.17);
                Quad(panel, a, a + offset, b + offset, b);
                Model(lamp, panel, i % 2 == 0 ? "#BC394D" : "#D57847", Finish.Lacquer);
                LightModel(rig, lamp, Shade("#C96743"), phase => .19 + .20 * HolidayMotion.Wave(phase + .33));
                Tube(lamp, "#F2C583", a, b, .017, .017, Finish.Brass);
                if (i % 2 == 0) Tube(lamp, "#E6AA6C", a, crown, .009, .014, Finish.Brass);
            }
            Oval(lamp, "#F4CF7A", crown + new Vector3D(0, 0, .019), .120, .120, .026, 0, Finish.Brass);
            Oval(lamp, "#A93B47", crown + new Vector3D(0, 0, .046), .077, .077, .015, 0);
            Oval(lamp, "#FFE1A5", crown + new Vector3D(0, 0, .062), .028, .028, .012, 0, Finish.Brass);
            var tassel = centerOfStar + new Vector3D(0, -.34, .14);
            Tube(lamp, "#E6AA6C", tassel, tassel + new Vector3D(0, -.22, .02), .012, .012, Finish.Brass);
            Oval(lamp, "#F2C583", tassel + new Vector3D(0, -.22, .02), .033, .037, .028, 0, Finish.Brass);
            Tube(lamp, "#D65B54", tassel + new Vector3D(0, -.23, .02),
                tassel + new Vector3D(.023, -.34, .02), .020, .042, Finish.Lacquer);
            var swing = Pivot(lamp, new Vector3D(.20, .16, 1), hook);
            rig.Animate(phase => swing.Angle = Math.Sin(phase * 2 * Math.PI) * 4);
            scene.Children.Add(lamp);
        }

        private static void PearlMoon(Rig rig, Point3D moon)
        {
            var scene = rig.Model;
            Revolve(scene, "#C4D7CD", new[] { 0, .60, .64, .64, .595, 0 },
                new[] { -.07, -.07, -.04, .085, .115, .115 }, 40,
                (x, y, z) => moon + new Vector3D(x, -z, y), Finish.Lacquer);
            LightModel(rig, scene, Shade("#C1D3CE"), phase => .11 + .13 * HolidayMotion.Wave(phase + .26));
            var pearl = Print(126, 126, drawing =>
            {
                var center = new Point(63, 63);
                var finish = new LinearGradientBrush(Shade("#F7ECD4"), Shade("#AFCFCD"), 48);
                finish.GradientStops.Insert(1, new GradientStop(Shade("#E5D5D8"), .42));
                finish.GradientStops.Insert(2, new GradientStop(Shade("#ADBDD1"), .72));
                drawing.DrawEllipse(finish, new Pen(Ink("#FFF1CD"), 1.5), center, 62, 62);
                drawing.PushClip(new EllipseGeometry(center, 61, 61));
                drawing.DrawGeometry(null, new Pen(Ink("#88FDF1CF"), 6),
                    Geometry.Parse("M -8,91 Q 38,44 73,60 Q 104,69 132,34"));
                drawing.DrawGeometry(null, new Pen(Ink("#538497A3"), 3),
                    Geometry.Parse("M -10,103 Q 31,53 76,69 Q 104,75 133,47"));
                drawing.DrawGeometry(null, new Pen(Ink("#A2E9F4E2"), 2),
                    Geometry.Parse("M -6,78 Q 33,40 70,53 Q 101,62 129,28"));
                drawing.Pop();
            });
            var face = new MeshGeometry3D();
            Quad(face, moon + new Vector3D(-.59, -.59, .117), moon + new Vector3D(.59, -.59, .117),
                moon + new Vector3D(.59, .59, .117), moon + new Vector3D(-.59, .59, .117));
            scene.Children.Add(new GeometryModel3D(face, pearl));
        }

        private static void BuildLacBird(Rig rig)
        {
            var scene = rig.Model;
            ContactShadow(scene, new Point3D(-.35, .237, .39), 2.88, 1.01);
            ReliefMountains(scene, "#4D6461", -.55, .31, new[] { 1.33, 1.46, .99, 1.37, .90, 1.61, 1.08, 1.30, .74 });
            ReliefMountains(scene, "#6E795F", -.33, .30, new[] { .64, 1.00, .88, 1.15, .72, .99, .75, 1.16, .61 });
            ReliefMountains(scene, "#65694D", -.12, .29, new[] { .48, .59, .73, .51, .70, .55, .64, .49, .50 });
            Oval(scene, "#D8A16D", new Point3D(1.28, 1.69, -.69), .28, .28, .055, 0, Finish.Lacquer);
            Box(scene, "#714C3D", new Point3D(-.27, .32, .43), 2.60, .18, .69);
            Box(scene, "#C08754", new Point3D(-.27, .40, .777), 2.32, .027, .025);

            var inlay = Print(240, 14, drawing =>
            {
                drawing.DrawRectangle(Ink("#644532"), null, new Rect(0, 0, 240, 14));
                var thread = new Pen(Ink("#E3B678"), 1.8);
                drawing.DrawLine(thread, new Point(3, 12), new Point(237, 12));
                for (int i = 0; i < 15; i++)
                {
                    double x = 8 + i * 16;
                    drawing.DrawLine(thread, new Point(x - 5, 8), new Point(x, 3));
                    drawing.DrawLine(thread, new Point(x, 3), new Point(x + 5, 8));
                }
            });
            var fascia = new MeshGeometry3D();
            Quad(fascia, new Point3D(-1.43, .269, .779), new Point3D(.89, .269, .779),
                new Point3D(.89, .380, .779), new Point3D(-1.43, .380, .779));
            scene.Children.Add(new GeometryModel3D(fascia, inlay));

            var bird = new Model3DGroup();
            var origin = new Point3D(-.23, 1.06, .53);
            ConvexPlate(bird, "#B27142", origin, .15, new[] { new Point(-1.26, -.17), new Point(-.45, .21),
                new Point(.40, .25), new Point(.58, .12), new Point(.29, -.052), new Point(-.49, -.20) });
            for (int i = 0; i < 5; i++)
            {
                double tipX = -.50 - i * .16;
                double tipY = .80 - i * .115;
                ConvexPlate(bird, i % 2 == 0 ? "#DFAC6C" : "#BE8955", origin + new Vector3D(0, 0, .10), .086,
                    new[] { new Point(tipX, tipY), new Point(tipX + .24, tipY - .065),
                        new Point(.11 - i * .093, .23 - i * .068), new Point(-.15 - i * .10, .08 - i * .036) });
                Tube(bird, "#FFE0A0", origin + new Vector3D(tipX + .05, tipY - .031, .208),
                    origin + new Vector3D(-.14 - i * .096, .15 - i * .035, .208), .012, .009, Finish.Brass);
            }
            for (int i = 0; i < 3; i++)
            {
                double x = -.87 + i * .21;
                Tube(bird, "#D49C62", origin + new Vector3D(x, -.05, .165),
                    origin + new Vector3D(x + .18, -.10, .166), .012, .009, Finish.Brass);
            }
            Tube(bird, "#D7A05F", origin + new Vector3D(.37, .16, .035),
                origin + new Vector3D(.53, .50, .053), .092, .073, Finish.Brass);
            ConvexPlate(bird, "#DFAC6F", origin, .15, new[] { new Point(.43, .45), new Point(.43, .60),
                new Point(.55, .68), new Point(.73, .65), new Point(.78, .53), new Point(.66, .45) });
            ConvexPlate(bird, "#EBC788", origin, .092, new[] { new Point(.68, .58), new Point(1.39, .55),
                new Point(.72, .485) });
            Oval(bird, "#432D2C", origin + new Vector3D(.64, .599, .17), .026, .026, .018, 0);
            foreach (double x in new[] { -.15, .15 })
            {
                var knee = origin + new Vector3D(x - .16, -.43, .02);
                var toe = origin + new Vector3D(x + .09, -.63, -.02);
                Tube(bird, "#BB8450", origin + new Vector3D(x, -.12, 0), knee, .033, .030, Finish.Brass);
                Tube(bird, "#DFB373", knee, toe, .029, .025, Finish.Brass);
                Tube(bird, "#D0A571", toe, toe + new Vector3D(.18, 0, .06), .023, .014, Finish.Brass);
            }
            scene.Children.Add(bird);
            SweepLight(rig, Shade("#FFCE7F"), -.30, 1.0, 1.26, .65);
        }

        private static void ReliefMountains(Model3DGroup scene, string color, double z, double bottom, double[] peaks)
        {
            const double start = -1.92;
            var step = 3.84 / (peaks.Length - 1);
            var mesh = new MeshGeometry3D();
            for (int i = 1; i < peaks.Length; i++)
            {
                double a = start + (i - 1) * step, b = a + step;
                Quad(mesh, new Point3D(a, bottom, z), new Point3D(b, bottom, z),
                    new Point3D(b, peaks[i], z), new Point3D(a, peaks[i - 1], z));
            }
            Model(scene, mesh, color, Finish.Lacquer);
        }

        private static void ConvexPlate(Model3DGroup scene, string color, Point3D origin, double depth, Point[] corners)
        {
            double winding = 0;
            for (int i = 0; i < corners.Length; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % corners.Length];
                winding += a.X * b.Y - a.Y * b.X;
            }
            if (winding < 0) Array.Reverse(corners);
            var mesh = new MeshGeometry3D();
            var front = new Point3D[corners.Length];
            var back = new Vector3D(0, 0, -depth);
            for (int i = 0; i < front.Length; i++) front[i] = origin + new Vector3D(corners[i].X, corners[i].Y, depth);
            for (int i = 1; i < front.Length - 1; i++)
                Quad(mesh, front[0], front[i], front[i + 1], front[i + 1]);
            for (int i = 0; i < front.Length; i++)
            {
                var a = front[i];
                var b = front[(i + 1) % front.Length];
                Quad(mesh, a, a + back, b + back, b);
            }
            Model(scene, mesh, color, Finish.Brass);
        }

        private static void BuildCrystalOrnament(Rig rig)
        {
            var scene = rig.Model;
            ContactShadow(scene, new Point3D(-.22, .239, .36), 2.24, 1.16);
            var tip = new Point3D(-.31, 1.92, .14);
            var bough = tip + new Vector3D(1.92, -.12, -.41);
            Tube(scene, "#8A6453", tip, bough, .041, .085);
            for (int i = 0; i < 6; i++)
            {
                var stem = tip + (bough - tip) * (.07 + i * .15);
                FirSprig(scene, stem, new Vector3D(-.38, -.32 + i * .025, .25 - i * .040), i % 2 == 0);
                FirSprig(scene, stem, new Vector3D(.40, .13 - i * .025, -.22), i % 2 != 0);
            }
            FirSprig(scene, tip, new Vector3D(-1.11, .018, -.17), true);

            var center = new Point3D(-.31, 1.10, .28);
            var cap = center + new Vector3D(0, .61, 0);
            Tube(scene, "#F0D08D", tip, cap + new Vector3D(0, .075, 0), .013, .014, Finish.Brass);
            Oval(scene, "#B84350", cap + new Vector3D(-.13, .11, .02), .173, .050, .046, 35, Finish.Lacquer);
            Oval(scene, "#BD4E58", cap + new Vector3D(.13, .10, .02), .173, .050, .046, -29, Finish.Lacquer);
            Oval(scene, "#D7575E", cap + new Vector3D(0, .087, .073), .059, .051, .036, 0, Finish.Lacquer);
            Oval(scene, "#AB3543", cap + new Vector3D(-.105, -.026, .12), .155, .034, .023, 53, Finish.Lacquer);
            Oval(scene, "#CA4657", cap + new Vector3D(.11, -.022, .11), .142, .031, .023, -50, Finish.Lacquer);

            var crystal = new Model3DGroup();
            Lathe(crystal, "#D9AA66", cap, .93, new[] { 0, .147, .126, 0 },
                new[] { -.04, -.04, .066, .066 }, Finish.Brass);
            CrystalFacets(crystal, center);
            var turn = Pivot(crystal, new Vector3D(0, 1, 0), center);
            rig.Animate(phase => turn.Angle = -9 + 19 * Math.Sin(phase * 2 * Math.PI));
            scene.Children.Add(crystal);
            SweepLight(rig, Shade("#F8D497"), -.31, .76, 1.09, .53);
            var smallBall = new Point3D(.86, 1.22, .10);
            var smallCap = smallBall + new Vector3D(0, .258, 0);
            Tube(scene, "#D9AA70", new Point3D(.88, 1.85, -.14), smallCap, .011, .011, Finish.Brass);
            Lathe(scene, "#EECB91", smallCap, .93, new[] { 0, .066, .057, 0 },
                new[] { -.022, -.022, .055, .055 }, Finish.Brass);
            Oval(scene, "#9F3147", smallBall, .265, .260, .238, 0, Finish.Lacquer);
            Lathe(scene, "#D5A568", smallBall, .92, new[] { .261, .267, .265 },
                new[] { -.031, -.022, -.010 }, Finish.Brass);

            FirSprig(scene, new Point3D(.31, .29, .55), new Vector3D(1.13, .10, -.18), true);
            for (int i = 0; i < 3; i++)
                Oval(scene, "#D15759", new Point3D(.58 + i * .113, .352 + (i % 2) * .035, .69 - i * .071),
                    .063, .056, .061, 0, Finish.Lacquer);
        }

        private static void FirSprig(Model3DGroup scene, Point3D start, Vector3D length, bool snow)
        {
            var tip = start + length;
            Tube(scene, "#54866F", start, tip, .024, .011);
            for (int i = 0; i < 6; i++)
            {
                var node = start + length * (.12 + .15 * i);
                double reach = 1 - .088 * i;
                foreach (double side in new[] { -1, 1 })
                {
                    var end = node + .17 * length + new Vector3D(.086 * side * reach, .026 * reach, .17 * side * reach);
                    Tube(scene, side > 0 ? "#77A794" : "#3F755D", node, end, .024, .007);
                }
                if (snow && i % 2 == 0)
                    Oval(scene, "#DBE4D8", node + new Vector3D(.012, .033, .045), .094 * reach, .023,
                        .049, 18);
            }
        }

        private static void CrystalFacets(Model3DGroup scene, Point3D center)
        {
            const int sides = 10;
            var heights = new[] { -.64, -.51, -.27, .0, .31, .50, .61 };
            var radii = new[] { .0, .35, .55, .647, .56, .35, .11 };
            var spectrum = new[] { "#95C5C3", "#B9D5D1", "#6D9EA6", "#DFE3CD", "#86B7BD", "#B6CFD6" };
            for (int band = 1; band < heights.Length; band++)
            {
                for (int face = 0; face < sides; face++)
                {
                    double left = face * 2 * Math.PI / sides;
                    double right = (face + 1) * 2 * Math.PI / sides;
                    double lowerShift = (band - 1) % 2 * .22, upperShift = band % 2 * .22;
                    var a = FacetPoint(center, heights[band - 1], radii[band - 1], left + lowerShift);
                    var b = FacetPoint(center, heights[band - 1], radii[band - 1], right + lowerShift);
                    var c = FacetPoint(center, heights[band], radii[band], right + upperShift);
                    var d = FacetPoint(center, heights[band], radii[band], left + upperShift);
                    var lower = new MeshGeometry3D();
                    var upper = new MeshGeometry3D();
                    Quad(lower, a, b, c, c);
                    Quad(upper, a, c, d, d);
                    Model(scene, lower, spectrum[(face + band * 2) % spectrum.Length], Finish.Lacquer);
                    Model(scene, upper, spectrum[(face * 3 + band) % spectrum.Length], Finish.Brass);
                    if (band == 3 || band == 4)
                        Tube(scene, "#E6D8AD", a, c, .011, .011, Finish.Brass);
                }
            }
        }

        private static Point3D FacetPoint(Point3D center, double height, double radius, double angle)
        {
            return center + new Vector3D(radius * Math.Cos(angle), height, -radius * Math.Sin(angle));
        }
    }
}
