using System.Windows;
using System.Windows.Media;

namespace Meowse
{
    internal static class MeowsePaint
    {
        internal static Color ColorOf(uint argb)
        {
            return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
        }

        internal static Brush Solid(uint argb)
        {
            var brush = new SolidColorBrush(ColorOf(argb));
            brush.Freeze();
            return brush;
        }

        internal static Brush Gradient(uint start, uint middle, uint end, double angle)
        {
            var brush = new LinearGradientBrush(new GradientStopCollection {
                new GradientStop(ColorOf(start), 0), new GradientStop(ColorOf(middle), .56), new GradientStop(ColorOf(end), 1)
            }, angle);
            brush.Freeze();
            return brush;
        }

        internal static Brush Glow(uint middle, uint edge, double x = .5, double y = .5)
        {
            var brush = new RadialGradientBrush(ColorOf(middle), ColorOf(edge)) { GradientOrigin = new Point(x, y) };
            brush.Freeze();
            return brush;
        }

        internal static Pen Stroke(Brush brush, double width)
        {
            var pen = new Pen(brush, width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round };
            pen.Freeze();
            return pen;
        }

        internal static Pen Stroke(uint color, double width) { return Stroke(Solid(color), width); }

        internal static Geometry Path(string data)
        {
            Geometry path = Geometry.Parse(data);
            path.Freeze();
            return path;
        }
    }
}
