using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowse
{
    internal static class MeowsePreview
    {
        private sealed class FixtureEvent
        {
            internal readonly int Time;
            internal readonly Action<Activity> Apply;
            internal FixtureEvent(int time, Action<Activity> apply) { Time = time; Apply = apply; }
        }

        private static readonly IntPtr Device = new IntPtr(1);
        private static readonly Geometry CursorGlyph = MeowsePaint.Path("M0,0 L0,13 L3.5,9.5 L6.1,15 L8.2,14 L5.7,8.8 L10.8,8.8Z");
        private static readonly Pen CursorOutline = MeowsePaint.Stroke(0xFF34303A, 1);

        [STAThread]
        private static void Main(string[] args)
        {
            string directory = args[0];
            Directory.CreateDirectory(directory);
            var input = new Activity();
            input.Reset(0);
            var fixture = new[] {
                Key(300, 0x1e), Key(480, 0x1e), Key(700, 0x1e), Key(940, 0x1e), Key(1150, 0x1e),
                Key(1200, 0x26), Key(1245, 0x14), Key(1315, 0x1e, 1), Key(1330, 0x10), Key(1410, 0x14, 1),
                Key(1460, 0x10, 1), Key(1490, 0x26, 1), Key(1580, 0x39), Key(1720, 0x39, 1),
                Key(1870, 0x1c), Key(2080, 0x1c, 1), Key(2150, 0x4d, 2), Key(2360, 0x4d, 3),
                Mouse(2490, 0, 27, -23), Mouse(2560, 0, 21, -14), Key(2600, 0x1e), Mouse(2750, 1, -39, 26),
                Mouse(2850, 0, -31, 24), Key(2880, 0x1e, 1), Key(2910, 0x1c), Mouse(3100, 2, 0, 0),
                Key(3135, 0x1c, 1), Mouse(3180, 4, 29, -20), Key(3200, 0x39), Key(3430, 0x39, 1),
                Mouse(3450, 8, 0, 0), Mouse(3520, 0x0400, 0, 0, -120),
                new FixtureEvent(3650, state => state.Touch(3650)),
                Key(5130, 0x1e), Key(5190, 0x1e, 1), Key(5250, 0x14), Key(5295, 0x14, 1),
                Key(5350, 0x23), Key(5390, 0x23, 1), Key(5440, 0x10), Key(5490, 0x10, 1),
                Key(5540, 0x21), Key(5590, 0x21, 1), Key(5640, 0x26), Key(5690, 0x26, 1),
                Key(5740, 0x12), Key(5790, 0x12, 1), Key(5840, 0x2c), Key(5890, 0x2c, 1),
                Key(5940, 0x22), Key(5990, 0x22, 1), Key(6040, 0x24), Key(6085, 0x24, 1),
                Key(6130, 0x02), Key(6175, 0x02, 1), Key(6220, 0x39), Key(6330, 0x39, 1),
                Mouse(6490, 0, 15, -9), Mouse(6610, 0, 12, -6), Mouse(6730, 0, -20, 4),
                Mouse(6860, 0, -24, 10), Mouse(6990, 0, -13, 9), Mouse(7130, 0, 8, -4),
                // Skip most of the idle countdown so the preview can show sleep and waking.
                new FixtureEvent(7260, state => state.Reset(7260 - 17550)),
                Mouse(9850, 0, -24, 17), Mouse(9930, 0, -16, 15),
                Mouse(10120, 0x10, 0, 0), Mouse(10320, 0x20, 0, 0),
                Key(10510, 0x39), Key(10780, 0x39, 1)
            };
            int next = 0;
            var view = new CatView();
            var sceneSize = new Size(CatView.SceneWidth, CatView.SceneHeight);
            view.Measure(sceneSize);
            view.Arrange(new Rect(sceneSize));

            var matte = args.Length > 1 && args[1] == "--transparent" ? null : MeowsePaint.Gradient(0xFFF9F0E9, 0xFFF4E9EE, 0xFFEBDFEE, 112);
            var box = new Rect(sceneSize);
            var composed = new DrawingVisual();
            int width = (int)sceneSize.Width, height = (int)sceneSize.Height;

            const int fps = 60;
            for (int i = 0; i < 684; i++)
            {
                int t = i * 1000 / fps;
                while (next < fixture.Length && fixture[next].Time <= t)
                {
                    fixture[next].Apply(input);
                    next++;
                }
                Vector pointer = input.Pointer(t);
                Vector gaze = new Vector(pointer.X / 21.0, -pointer.Y / 23.0);
                bool showCursor = t >= 6490 && t < 7260;
                double sweep = MotionPose.Smooth((t - 6490) / 760.0);
                var cursor = new Point(277 - 163 * sweep, 104 - 53 * Math.Sin(Math.PI * sweep));
                if (showCursor) gaze = CatView.CursorGaze(cursor.X / width, cursor.Y / height);
                view.SetFrame(input, t, gaze.X, gaze.Y, t >= 3650 ? 3650 : -10000, false, true, -1);
                view.UpdateLayout();
                var subject = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                subject.Render(view);
                using (DrawingContext draw = composed.RenderOpen())
                {
                    if (matte != null) draw.DrawRectangle(matte, null, box);
                    draw.DrawImage(subject, box);
                    if (showCursor)
                    {
                        draw.PushTransform(new TranslateTransform(cursor.X, cursor.Y));
                        draw.DrawGeometry(Brushes.White, CursorOutline, CursorGlyph);
                        draw.Pop();
                    }
                }
                var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                image.Render(composed);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(image));
                using (FileStream frame = File.Create(Path.Combine(directory, i.ToString("D4", CultureInfo.InvariantCulture) + ".png")))
                    png.Save(frame);
            }
        }

        private static FixtureEvent Key(int time, int scan, int flags = 0)
        {
            return new FixtureEvent(time, state => RawInput.DecodeKeyboard(state, Device, time, scan, flags));
        }

        private static FixtureEvent Mouse(int time, int flags, int x, int y, short scroll = 0)
        {
            return new FixtureEvent(time, state => RawInput.DecodeMouse(state, Device, time, flags, x, y, scroll));
        }
    }
}
