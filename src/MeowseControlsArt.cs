using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Meowse
{
    internal static class ControlsArt
    {
        private enum KeyFinish { Graphite, Silver, Orange }

        private const double TurnX = 400;
        private const double TurnY = 510;
        private const double KeySink = 1.7;
        private static readonly Point MouseHome = new Point(80, 211);
        private static readonly Rect Deck = new Rect(79.5, 216, 211.5, 73);
        private static readonly Matrix BoardProjection = MakeBoardProjection();
        private static readonly Matrix MouseProjection = MakeMouseProjection();
        internal static readonly Vector KeyTravel = BoardProjection.Transform(new Vector(0, KeySink));
        private static readonly Brush Floor = MeowsePaint.Glow(0x5940444C, 0x0040444C);
        private static readonly Brush CaseFront = MeowsePaint.Gradient(0xFF424952, 0xFF282E36, 0xFF161A20, 90);
        private static readonly Brush CaseTop = MeowsePaint.Gradient(0xFF707981, 0xFF464D55, 0xFF30363D, 83);
        private static readonly Brush Slots = MeowsePaint.Solid(0xFF161B20);
        private static readonly Brush[] KeyFaces = {
            MeowsePaint.Gradient(0xFF484F56, 0xFF353C44, 0xFF272D34, 92),
            MeowsePaint.Gradient(0xFFF5F5F1, 0xFFE0E3E3, 0xFFBDC3C8, 92),
            MeowsePaint.Gradient(0xFFFFA054, 0xFFF57533, 0xFFD85220, 92)
        };
        private static readonly Brush LightInk = MeowsePaint.Solid(0xFFE6EDF1);
        private static readonly Brush DarkInk = MeowsePaint.Solid(0xFF293139);
        private static readonly Brush KeyPressedMint = MeowsePaint.Gradient(0xFFD5F8C9, 0xFF9DDBA6, 0xFF68A77C, 92);
        private static readonly Brush KeyPressedAmber = MeowsePaint.Gradient(0xFFFFEAAC, 0xFFFFC16F, 0xFFCA883F, 92);
        private static readonly Pen KeyboardEdge = MeowsePaint.Stroke(0xFF181E24, 1.25);
        private static readonly Pen KeyEdge = MeowsePaint.Stroke(0xA91A2025, .68);
        private static readonly Pen FrameRim = MeowsePaint.Stroke(0x626E7A85, 1.15);
        private static readonly Pen SpaceMark = MeowsePaint.Stroke(0xB94F2B20, .87);
        private static readonly Brush MouseBase = MeowsePaint.Gradient(0xFF939DA8, 0xFF697481, 0xFF535D68, 90);
        private static readonly Brush MouseBody = MeowsePaint.Gradient(0xFFE1E6EA, 0xFFADB6BF, 0xFF7B8692, 76);
        private static readonly Brush MouseButton = MeowsePaint.Gradient(0xFFC7CFD5, 0xFFA6AFB8, 0xFF838E98, 88);
        private static readonly Pen MouseEdge = MeowsePaint.Stroke(0xFF545F6C, 1.28);
        private static readonly Pen MouseSeam = MeowsePaint.Stroke(0xB454606B, .78);
        private static readonly Pen MouseGlint = MeowsePaint.Stroke(0xBFF2F6FA, 1.2);
        private static readonly Brush Wheel = MeowsePaint.Gradient(0xFF75818D, 0xFF4E5965, 0xFF39414A, 90);
        private static readonly Brush LeftClick = MeowsePaint.Gradient(0xFF94F5CB, 0xFF3FD8AD, 0xFF20A58C, 81);
        private static readonly Brush RightClick = MeowsePaint.Gradient(0xFFFFD68B, 0xFFFFA753, 0xFFE77332, 81);
        private static readonly Brush MiddleClick = MeowsePaint.Solid(0xFFC79BFF);
        private static readonly Pen LeftClickInk = MeowsePaint.Stroke(0xFF16806F, 2.1);
        private static readonly Pen RightClickInk = MeowsePaint.Stroke(0xFFBF561D, 2.1);
        private static readonly Pen MiddleClickInk = MeowsePaint.Stroke(0xFF7951AE, 2);
        private static readonly Geometry MouseShell = MeowsePaint.Path(
            "M-3,-21 C6,-22 14,-17 17,-9 C20,-1 18,11 13,18 C9,23 -4,25 -11,21 C-17,17 -20,8 -19,0 C-18,-11 -13,-20 -3,-21Z");
        private static readonly Geometry MouseLeft = MeowsePaint.Path(
            "M-16,0 Q-10,-3 -2,-1 L-2,20 C-7,22 -14,18 -16,14 Q-18,8 -16,0Z");
        private static readonly Geometry MouseRight = MeowsePaint.Path(
            "M15,-1 Q9,-3 2,-1 L2,20 C8,20 13,17 15,12 Q17,6 15,-1Z");
        private static readonly Dictionary<KeyCap, FormattedText> Legends = MakeLegends(false);
        private static readonly Dictionary<KeyCap, FormattedText> PressedLegends = MakeLegends(true);

        private static Matrix MakeBoardProjection()
        {
            Matrix matrix = Matrix.Identity;
            matrix.Translate(-181, -215);
            matrix.Scale(.75, .68);
            matrix.Skew(-7, 0);
            matrix.Rotate(9);
            matrix.Translate(181, 215);
            return matrix;
        }

        private static Matrix MakeMouseProjection()
        {
            Matrix matrix = Matrix.Identity;
            matrix.Scale(.79, .74);
            matrix.Rotate(13);
            return matrix;
        }

        private static Point Turn(Point point) { return new Point(TurnX - point.X, TurnY - point.Y); }
        internal static Point BoardPoint(Point original) { return BoardProjection.Transform(Turn(original)); }
        internal static Point BoardLocal(Point viewer)
        {
            Matrix inverse = BoardProjection;
            inverse.Invert();
            return Turn(inverse.Transform(viewer));
        }

        internal static Rect KeyBounds(KeyCap key)
        {
            Rect bounds = UnscaledKeyBounds(key);
            bounds.Transform(BoardProjection);
            return bounds;
        }

        private static Rect UnscaledKeyBounds(KeyCap key) { return new Rect(Turn(key.Bounds.BottomRight), key.Bounds.Size); }

        internal static Hand ViewerHand(Hand physical)
        {
            switch (physical)
            {
                case Hand.Left: return Hand.Right;
                case Hand.Right: return Hand.Left;
                default: return Hand.Space;
            }
        }

        internal static Point MousePoint(Vector pointer)
        {
            return MouseHome + new Vector(pointer.X * .28, pointer.Y * .43);
        }

        internal static Point MouseContact(Vector pointer) { return MousePoint(pointer) + MouseProjection.Transform(new Vector(0, -4)); }

        internal static void DrawFloor(DrawingContext draw, Point seat, Vector pointer)
        {
            Point mouse = MousePoint(pointer);
            draw.DrawEllipse(Floor, null, seat + new Vector(2, 4), 53, 11);
            draw.DrawEllipse(Floor, null, mouse + new Vector(2, 14), 21, 9);
            draw.PushTransform(new MatrixTransform(BoardProjection));
            draw.DrawEllipse(Floor, null, new Point(185, 282), 111, 19);
            draw.Pop();
        }

        internal static void Draw(DrawingContext draw, Activity activity, long now, Vector pointer, bool enabled, double spaceEffect)
        {
            draw.PushTransform(new MatrixTransform(BoardProjection));
            Rect front = Deck;
            front.Offset(0, 3.6);
            draw.DrawRoundedRectangle(CaseFront, KeyboardEdge, front, 8, 8);
            draw.DrawRoundedRectangle(CaseTop, KeyboardEdge, Deck, 7.4, 7.4);
            Rect inset = Deck;
            inset.Inflate(-3.1, -3.4);
            draw.DrawRoundedRectangle(Slots, FrameRim, inset, 5.3, 5.3);

            foreach (KeyCap key in KeyboardDeck.Caps)
            {
                double depth = enabled ? activity.Depth(key, now) : 0;
                if (key.Hand == Hand.Space) depth = Math.Max(depth, spaceEffect);
                Rect face = UnscaledKeyBounds(key);
                Rect shadow = face;
                shadow.Offset(0, 1.9);
                draw.DrawRoundedRectangle(Brushes.Black, null, shadow, 1.7, 1.7);
                face.Offset(0, depth * KeySink);
                bool pressed = depth > .24;
                Brush fill = pressed ? (key.Hand == Hand.Left ? KeyPressedMint : KeyPressedAmber) : KeyFaces[(int)Finish(key)];
                draw.DrawRoundedRectangle(fill, KeyEdge, face, 1.7, 1.7);
                double x = face.X + face.Width * .5, y = face.Y + face.Height * .5;
                if (key.Hand == Hand.Space)
                {
                    draw.DrawLine(SpaceMark, new Point(x - 6.1, y), new Point(x + 6.1, y));
                    continue;
                }
                FormattedText text;
                if (!(pressed ? PressedLegends : Legends).TryGetValue(key, out text)) continue;
                draw.PushTransform(new RotateTransform(180, x, y));
                draw.DrawText(text, new Point(x - text.Width / 2, y - text.Height / 2));
                draw.Pop();
            }
            draw.Pop();

            DrawMouse(draw, MousePoint(pointer), enabled ? activity.MouseButton(0, now) : 0,
                enabled ? activity.MouseButton(1, now) : 0, enabled ? activity.MouseButton(2, now) : 0,
                enabled ? activity.Scroll(now) : 0, now);
        }

        private static void DrawMouse(DrawingContext draw, Point center,
            double left, double right, double middle, double scroll, long now)
        {
            draw.PushTransform(new TranslateTransform(center.X, center.Y));
            draw.PushTransform(new MatrixTransform(MouseProjection));
            draw.PushTransform(new TranslateTransform(0, 2.8));
            draw.DrawGeometry(MouseBase, MouseEdge, MouseShell);
            draw.Pop();
            draw.DrawGeometry(MouseBody, MouseEdge, MouseShell);
            // The mouse faces away from the cat, like the keyboard.
            DrawMouseButton(draw, MouseLeft, right, RightClick, RightClickInk, -1);
            DrawMouseButton(draw, MouseRight, left, LeftClick, LeftClickInk, 1);
            var wheel = new Rect(-3, 1 + middle * 1.7 + scroll * Math.Sin(now / 24.0) * 2, 6, 9);
            draw.DrawRoundedRectangle(Wheel, MouseSeam, wheel, 2.4, 2.4);
            draw.DrawLine(MouseGlint, new Point(wheel.Left + 1.3, wheel.Top + 2.7),
                new Point(wheel.Right - 1.3, wheel.Top + 2.7));
            if (middle > .03)
            {
                draw.PushOpacity(middle);
                draw.DrawRoundedRectangle(MiddleClick, MiddleClickInk, wheel, 2.7, 2.7);
                draw.DrawLine(MiddleClickInk, new Point(0, 24), new Point(0, 30));
                draw.Pop();
            }
            draw.DrawLine(MouseGlint, new Point(-10, -14), new Point(-4, -17));
            draw.Pop();
            draw.Pop();
        }

        private static void DrawMouseButton(DrawingContext draw, Geometry cap, double depth, Brush active, Pen click, int side)
        {
            draw.PushTransform(new TranslateTransform(0, depth * 1.65));
            draw.DrawGeometry(MouseButton, MouseSeam, cap);
            if (depth > .03)
            {
                draw.PushOpacity(Math.Min(1, depth * 1.2));
                draw.DrawGeometry(active, click, cap);
                draw.Pop();
            }
            draw.Pop();
            if (depth <= .03) return;
            draw.PushOpacity(depth);
            draw.DrawLine(click, new Point(side * 12, 23), new Point(side * 15.5, 28));
            draw.DrawLine(click, new Point(side * 17, 19), new Point(side * 22, 22));
            draw.Pop();
        }

        private static KeyFinish Finish(KeyCap key)
        {
            switch (key.Legend)
            {
                case "ESC": case "SPACE": case "↵": case "↑": case "↓": case "←": case "→":
                    return KeyFinish.Orange;
                case "F5": case "F6": case "F7": case "F8": case "TAB": case "CAPS":
                case "⇧": case "CTRL": case "ALT": case "◇": case "⌫": case "≡":
                case "INS": case "DEL": case "HM": case "END": case "P↑": case "P↓":
                    return KeyFinish.Silver;
                default:
                    return KeyFinish.Graphite;
            }
        }

        private static Dictionary<KeyCap, FormattedText> MakeLegends(bool pressed)
        {
            var result = new Dictionary<KeyCap, FormattedText>();
            foreach (KeyCap key in KeyboardDeck.Caps)
            {
                string legend = key.Legend;
                if (legend.Length == 0 || key.Hand == Hand.Space) continue;
                double size = legend.Length == 1 ? 5.9 : 4.25;
                Brush ink = !pressed && Finish(key) == KeyFinish.Graphite ? LightInk : DarkInk;
                result.Add(key, new FormattedText(legend, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Semibold"), size, ink, 1.0));
            }
            return result;
        }
    }
}
