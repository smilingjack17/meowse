using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowse
{
    internal static class KittenArt
    {
        private const double ArtScale = .176;
        internal static readonly Matrix SeatMatrix = new Matrix(ArtScale, 0, 0, ArtScale, 76, -1);
        private static readonly Rect SourceBounds = new Rect(0, 0, 1216, 1294);
        private static readonly BitmapSource Artwork = LoadArtwork();
        private static readonly Point LeftRoot = new Point(511, 875);
        private static readonly Point RightRoot = new Point(687, 871);
        private static readonly Point LeftPaw = new Point(521, 1207);
        private static readonly Point RightPaw = new Point(670, 1205);
        private static readonly Point NoseLine = new Point(594, 513);
        private static readonly Geometry LeftLeg = MeowsePaint.Path(
            "M430,870 Q506,843 591,875 C606,925 565,1089 582,1156 L589,1247 H453 L459,1172 C485,1145 444,969 430,870Z");
        private static readonly Geometry RightLeg = MeowsePaint.Path(
            "M613,875 Q679,848 770,864 C764,952 715,1098 729,1167 L739,1247 H605 L600,1165 C632,1131 590,961 613,875Z");
        private static readonly Geometry LeftPad = Geometry.Combine(LeftLeg,
            new EllipseGeometry(new Point(521, 1207), 69, 53), GeometryCombineMode.Intersect, null);
        private static readonly Geometry RightPad = Geometry.Combine(RightLeg,
            new EllipseGeometry(new Point(670, 1205), 69, 53), GeometryCombineMode.Intersect, null);
        private static readonly Geometry Tail = MeowsePaint.Path(
            "M840,1036 C901,1036 941,979 977,911 Q1020,808 1167,795 L1216,807 L1216,1146 H804Z");
        private static readonly Geometry Body = Geometry.Combine(
            MeowsePaint.Path("M0,572 H814 L888,950 C876,1011 869,1058 852,1106 Q844,1144 814,1172 L815,1231 H306 L299,1090Z"),
            Geometry.Combine(LeftLeg, RightLeg, GeometryCombineMode.Union, null), GeometryCombineMode.Exclude, null);
        private static readonly Geometry ForelegBacking = MeowsePaint.Path(
            "M397,806 Q578,780 794,806 C800,891 767,962 743,1043 L721,1167 Q618,1215 459,1177 C435,1063 406,914 397,806Z");
        private static readonly Geometry HeadShape = MeowsePaint.Path(
            "M0,0 H1216 V565 H826 C793,569 793,598 745,621 Q586,656 430,618 C401,606 391,569 346,565 H0Z");
        private static readonly Rect LeftEye = new Rect(435, 373, 127, 114);
        private static readonly Rect RightEye = new Rect(624, 373, 124, 114);
        private static readonly Rect LeftEyePatch = new Rect(427, 367, 143, 128);
        private static readonly Rect RightEyePatch = new Rect(616, 367, 140, 128);
        private static readonly Rect LeftEyeBacking = Rect.Inflate(LeftEyePatch, 10, 10);
        private static readonly Rect RightEyeBacking = Rect.Inflate(RightEyePatch, 10, 10);
        private static readonly Geometry Head = Geometry.Combine(HeadShape,
            Geometry.Combine(new RectangleGeometry(LeftEyePatch), new RectangleGeometry(RightEyePatch), GeometryCombineMode.Union, null),
            GeometryCombineMode.Exclude, null);
        private static readonly Rect PhotoBounds = new Rect(351, 247, 480, 382);
        private static readonly Brush FurPatch = FurSample(new Rect(526, 678, 160, 126));
        private static readonly Drawing TorsoDrawing = MakeTorsoDrawing();
        private static readonly Pen WristLight = MeowsePaint.Stroke(0x687A8269, .72);
        private static readonly Pen EchoEdge = MeowsePaint.Stroke(0xC88A999D, .91);
        private static readonly Brush Iris = MeowsePaint.Gradient(0xFFE2FD6C, 0xFFD7F861, 0xFFCFF65A, 100);
        private static readonly Brush Pupil = MeowsePaint.Solid(0xFF080908);
        private static readonly Brush EyeGlint = MeowsePaint.Solid(0xF7FFFFFF);
        private static readonly Pen Lid = MeowsePaint.Stroke(0xB49E9B9D, 7);
        private static readonly Brush SleepInk = MeowsePaint.Solid(0xFFD7C2EC);
        private static readonly Brush BubbleFill = MeowsePaint.Glow(0xEFF8FDFF, 0xAE89BBF0, .41, .32);
        private static readonly Pen BubbleRim = MeowsePaint.Stroke(0xDE89B8E4, 1.15);
        private static readonly Pen PopInk = MeowsePaint.Stroke(0xED78AFDD, 1.65);
        private static readonly Pen Accent = MeowsePaint.Stroke(0xFF957D9E, 1.75);
        private static readonly Geometry Ticks = MeowsePaint.Path("M-6,0 Q0,-4 4,-10 M4,4 Q13,3 17,-3");

        private static BitmapSource LoadArtwork()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Meowse.Kedi"))
            {
                var image = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                image.Freeze();
                return image;
            }
        }

        private static Brush FurSample(Rect region)
        {
            var brush = new ImageBrush(Artwork) { ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = region, Stretch = Stretch.Fill };
            brush.Freeze();
            return brush;
        }

        private static Drawing MakeTorsoDrawing()
        {
            var result = new DrawingGroup();
            using (DrawingContext draw = result.Open())
            {
                draw.DrawGeometry(FurPatch, null, ForelegBacking);
                DrawLayer(draw, Body);
            }
            result.Freeze();
            return result;
        }

        internal static Matrix ChestMatrix(double x, double y, MotionPose pose)
        {
            Matrix result = SeatMatrix;
            result.Translate(x - pose.BodyYaw * 5, Math.Min(22, y + pose.Breath * 1.2 + pose.Squash * 10));
            return result;
        }

        internal static Point PawRest(Matrix body, int side)
        {
            return body.Transform(side < 0 ? LeftPaw : RightPaw);
        }

        internal static Point SeatContact { get { return SeatMatrix.Transform(new Point(593, 1225)); } }

        internal static void DrawSeatedTorso(DrawingContext draw)
        {
            draw.PushTransform(new MatrixTransform(SeatMatrix));
            draw.DrawDrawing(TorsoDrawing);
            draw.Pop();
        }

        internal static void DrawBody(DrawingContext draw, TorsoSkin skin, Matrix chest, MotionPose pose)
        {
            draw.PushTransform(new MatrixTransform(SeatMatrix));
            draw.PushTransform(new RotateTransform(-pose.Tail * 9 + pose.Sleep * 8, 853, 1050));
            DrawLayer(draw, Tail);
            draw.Pop();
            draw.Pop();

            skin.Draw(draw, chest);
        }

        internal static ForelegPose PlaceForeleg(Matrix body, Point contact, int side, double mouseReach = 0)
        {
            Point mount = side < 0 ? LeftRoot : RightRoot;
            Vector toward = contact - PawRest(SeatMatrix, side);
            double step = MotionPose.Smooth(toward.Length / 48);
            mount.Y -= (53 + mouseReach * 88) * step;
            Point root = SeatMatrix.Transform(mount);
            Point shoulder = TorsoSkin.Joint(root, body);
            double row = MotionPose.Smooth((contact.Y - 218) / 49);
            double protraction = step * ((5 + row * 11) * (1 - mouseReach) + 2.4 * mouseReach);
            shoulder += new Vector(Math.Max(-7, Math.Min(7, toward.X * .087)), protraction);

            // At the deepest keys the shoulder blade advances along the chest before the elbow opens.
            Vector reach = contact - shoulder;
            if (reach.Length > ForelegPose.ReachLimit - 2)
                shoulder += reach / reach.Length * Math.Min(15, reach.Length - ForelegPose.ReachLimit + 2);
            return ForelegPose.Solve(shoulder, contact, side, .21 - mouseReach * .11);
        }

        internal static void DrawPaw(DrawingContext draw, Matrix body, Point contact, int side, double pressure,
            bool echo = false, double mouseReach = 0)
        {
            double distance = (contact - PawRest(SeatMatrix, side)).Length;
            double lean = TorsoSkin.ChestOffset(body).Length * .65;
            double moving = echo ? 1 : MotionPose.Smooth((Math.Max(distance, lean) - 1.8) / 8);
            if (moving < 1)
            {
                draw.PushOpacity(1 - moving);
                draw.PushTransform(new MatrixTransform(SeatMatrix));
                DrawLayer(draw, side < 0 ? LeftLeg : RightLeg);
                draw.Pop();
                draw.Pop();
            }
            if (moving <= 0) return;

            ForelegPose leg = PlaceForeleg(body, contact, side, mouseReach);
            draw.PushOpacity(moving);
            Geometry highlight;
            Geometry limb = ForelegOutline(leg, side, out highlight);
            draw.DrawGeometry(FurPatch, echo ? EchoEdge : null, limb);
            if (!echo) draw.DrawGeometry(null, WristLight, highlight);
            Vector facing = leg.Wrist - leg.Elbow;
            double angle = Math.Max(-52, Math.Min(52, Vector.AngleBetween(new Vector(0, 1), facing) * .64));
            Point pad = side < 0 ? LeftPaw : RightPaw;
            Matrix finish = Matrix.Identity;
            finish.Translate(-pad.X, -pad.Y);
            finish.Scale(ArtScale * (.93 + pressure * .07), ArtScale * (1 - pressure * .11));
            finish.Rotate(angle);
            finish.Translate(leg.Paw.X, leg.Paw.Y);
            draw.PushTransform(new MatrixTransform(finish));
            DrawLayer(draw, side < 0 ? LeftPad : RightPad);
            draw.Pop();
            draw.Pop();
        }

        private static Geometry ForelegOutline(ForelegPose leg, int side, out Geometry highlight)
        {
            const int Steps = 12;
            var inner = new Point[Steps + 1];
            var outer = new Point[Steps + 1];
            Point control = leg.Elbow + (leg.Elbow - PawMotion.Mix(leg.Shoulder, leg.Wrist, .5)) * .36;
            Vector rear = control - leg.Shoulder;
            Vector front = leg.Wrist - control;
            for (int i = 0; i <= Steps; i++)
            {
                double t = i / (double)Steps, back = 1 - t;
                Point center = leg.Shoulder + rear * (2 * t * back) + (leg.Wrist - leg.Shoulder) * (t * t);
                Vector tangent = rear * back + front * t;
                if (tangent.LengthSquared < .0001) tangent = leg.Wrist - leg.Shoulder;
                var normal = new Vector(-tangent.Y, tangent.X);
                normal.Normalize();
                double radius = 10.6 - 4.9 * t + Math.Sin(Math.PI * t) * .38;
                inner[i] = center + normal * radius;
                outer[i] = center - normal * radius;
            }
            var geometry = new StreamGeometry();
            using (StreamGeometryContext path = geometry.Open())
            {
                path.BeginFigure(inner[0], true, true);
                for (int i = 1; i <= Steps; i++) path.LineTo(inner[i], true, true);
                for (int i = Steps; i >= 0; i--) path.LineTo(outer[i], true, true);
                rear.Normalize();
                path.QuadraticBezierTo(leg.Shoulder - rear * 12, inner[0], true, true);
            }
            Point[] edges = side < 0 ? outer : inner;
            var accent = new StreamGeometry();
            using (StreamGeometryContext path = accent.Open())
            {
                path.BeginFigure(edges[7], false, false);
                for (int i = 8; i <= Steps - 1; i++) path.LineTo(edges[i], true, true);
            }
            highlight = accent;
            return geometry;
        }

        private static void DrawLayer(DrawingContext draw, Geometry region)
        {
            draw.PushClip(region);
            draw.DrawImage(Artwork, SourceBounds);
            draw.Pop();
        }

        internal static Matrix HeadMatrix(Matrix body, MotionPose pose, double lean)
        {
            Matrix head = body;
            Point neck = head.Transform(new Point(591, 592));
            head.ScaleAt(1 + pose.HeadPitch * .025, 1 - pose.HeadPitch * .15, neck.X, neck.Y);
            head.RotateAt(pose.HeadAngle * .76 + lean, neck.X, neck.Y);
            head.Translate(pose.HeadX * .72, pose.HeadY * .74 + pose.HeadPitch * 7.5);
            return head;
        }

        internal static bool IsOverHead(Point point, Matrix head)
        {
            head.Invert();
            Point local = head.Transform(point);
            double x = (local.X - 595) / 239;
            double y = (local.Y - 428) / 207;
            return x * x + y * y <= 1;
        }

        internal static double PetDirection(Point point, Matrix head)
        {
            head.Invert();
            double side = (head.Transform(point).X - 594) / 120;
            return side < 0 ? Math.Min(-.55, side) : Math.Max(.55, side);
        }

        internal static void DrawHead(DrawingContext draw, Matrix head, MotionPose pose, BitmapSource photo)
        {
            draw.PushTransform(new MatrixTransform(head));
            if (photo == null)
            {
                draw.DrawRectangle(FurPatch, null, LeftEyeBacking);
                draw.DrawRectangle(FurPatch, null, RightEyeBacking);
                DrawLayer(draw, Head);
                DrawEye(draw, LeftEye, pose, 1 - pose.Suspicion * .28);
                DrawEye(draw, RightEye, pose, 1 + pose.Suspicion * .05);
            }
            else
            {
                var clip = new EllipseGeometry(PhotoBounds);
                draw.PushClip(clip);
                double scale = Math.Max(PhotoBounds.Width / photo.PixelWidth, PhotoBounds.Height / photo.PixelHeight);
                double w = photo.PixelWidth * scale, h = photo.PixelHeight * scale;
                draw.DrawImage(photo, new Rect(591 - w / 2, 438 - h / 2, w, h));
                draw.Pop();
            }
            draw.Pop();
        }

        private static void DrawEye(DrawingContext draw, Rect bounds, MotionPose pose, double expression)
        {
            double cx = bounds.X + bounds.Width / 2, cy = bounds.Y + bounds.Height / 2;
            double rx = bounds.Width / 2;
            double ry = bounds.Height / 2 * Math.Min(1.15, pose.EyeOpen * expression);
            if (ry < 5)
            {
                var line = new StreamGeometry();
                using (StreamGeometryContext path = line.Open())
                {
                    path.BeginFigure(new Point(cx - rx * .69, cy + 4), false, false);
                    path.QuadraticBezierTo(new Point(cx, cy + 24), new Point(cx + rx * .69, cy + 4), true, false);
                }
                draw.DrawGeometry(null, Lid, line);
                return;
            }

            var eye = new StreamGeometry();
            using (StreamGeometryContext path = eye.Open())
            {
                path.BeginFigure(new Point(cx - rx, cy + 8), true, true);
                path.BezierTo(new Point(cx - rx, cy - ry * .51), new Point(cx - rx * .50, cy - ry), new Point(cx, cy - ry), true, false);
                path.BezierTo(new Point(cx + rx * .52, cy - ry), new Point(cx + rx, cy - ry * .50), new Point(cx + rx, cy + 8), true, false);
                path.BezierTo(new Point(cx + rx, cy + ry), new Point(cx - rx, cy + ry * 1.22), new Point(cx - rx, cy + 8), true, false);
            }
            draw.DrawGeometry(Iris, null, eye);
            draw.PushClip(eye);
            double pupil = 15.8 + pose.Pet * 24 + pose.Alert * 4;
            var pupilCenter = new Point(cx + pose.LookX * (25 - pose.Pet * 14), cy + pose.LookY * (13 + pose.HeadPitch * 11));
            draw.DrawEllipse(Pupil, null, pupilCenter, pupil, 38.8 + pose.Pet * 4);
            draw.DrawEllipse(EyeGlint, null, new Point(cx - 21 + pose.LookX * 6, cy - 15), 6.1, 7.5);
            draw.Pop();
        }

        internal static void DrawEffects(DrawingContext draw, Matrix head, MotionPose pose, long now, long poppedAt, bool paused)
        {
            Point anchor = head.Transform(NoseLine);
            double breath = .87 + .13 * Math.Sin(now / 300.0);
            if (pose.Bubble > .01)
            {
                double radius = (5 + 6 * breath) * pose.Bubble;
                var center = new Point(anchor.X + radius * .67, anchor.Y + radius * .57);
                draw.PushOpacity(pose.Bubble);
                draw.DrawEllipse(BubbleFill, BubbleRim, center, radius * .92, radius);
                draw.DrawEllipse(EyeGlint, null, new Point(center.X - radius * .31, center.Y - radius * .43), radius * .17, radius * .24);
                draw.Pop();
            }
            long age = now - poppedAt;
            if (age >= 0 && age < 315)
            {
                double t = age / 315.0;
                var center = new Point(anchor.X + 6, anchor.Y + 5);
                draw.PushOpacity(1 - t);
                double radius = 6 + t * 20;
                for (int i = 0; i < 6; i++)
                {
                    double angle = i * Math.PI / 3 + .21;
                    var direction = new Vector(Math.Cos(angle), Math.Sin(angle));
                    draw.DrawLine(PopInk, center + direction * radius, center + direction * (radius + 4.5 - t * 2.5));
                }
                draw.Pop();
            }

            if (pose.Sleep > .25)
            {
                for (int i = 0; i < 3; i++)
                {
                    double drift = ((now / 1850.0 + i * .26) % 1);
                    draw.PushOpacity(pose.Sleep * Math.Sin(drift * Math.PI));
                    var text = new FormattedText("z", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        new Typeface("Segoe UI Semibold"), 10 + drift * 18, SleepInk, 1.0);
                    draw.DrawText(text, new Point(anchor.X + 43 + drift * 44, anchor.Y - 15 - drift * 53));
                    draw.Pop();
                }
            }
            if (pose.Impact > .045)
            {
                Rect space = ControlsArt.KeyBounds(KeyboardDeck.Get(0x39));
                draw.PushTransform(new TranslateTransform(space.Right + 10, space.Top - 5));
                draw.PushTransform(new ScaleTransform(pose.Impact, pose.Impact));
                draw.DrawGeometry(null, Accent, Ticks);
                draw.Pop();
                draw.Pop();
            }
            if (paused)
            {
                draw.DrawEllipse(Pupil, BubbleRim, new Point(316, 194), 8, 8);
                draw.DrawLine(BubbleRim, new Point(314, 191), new Point(314, 197));
                draw.DrawLine(BubbleRim, new Point(318, 191), new Point(318, 197));
            }
        }
    }
}
