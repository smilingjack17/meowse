using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Meowse
{
    internal sealed class TorsoSkin
    {
        private const int Density = 2;
        private const double ShoulderY = 113;
        private const double HipY = 193;
        private static readonly Int32Rect Source = new Int32Rect(121, 96, 116, 125);
        private static readonly Int32Rect Canvas = new Int32Rect(65, 86, 228, 145);
        private static readonly Rect Display = new Rect(Canvas.X, Canvas.Y, Canvas.Width, Canvas.Height);
        private static readonly Int32Rect Pixels = new Int32Rect(0, 0, Canvas.Width * Density, Canvas.Height * Density);
        private static readonly byte[] RestSkin = RenderSource();
        private readonly WriteableBitmap image = new WriteableBitmap(Pixels.Width, Pixels.Height,
            Density * 96, Density * 96, PixelFormats.Pbgra32, null);
        private readonly byte[] deformed = new byte[Pixels.Width * Pixels.Height * 4];
        private Vector previous = new Vector(double.NaN, double.NaN);

        internal static Vector ChestOffset(Matrix chest)
        {
            return new Vector(chest.OffsetX - KittenArt.SeatMatrix.OffsetX, chest.OffsetY - KittenArt.SeatMatrix.OffsetY);
        }

        internal static Point Joint(Point rest, Matrix chest)
        {
            return rest + ChestOffset(chest) * Weight(rest.Y);
        }

        internal void Draw(DrawingContext draw, Matrix chest)
        {
            Vector offset = ChestOffset(chest);
            if (double.IsNaN(previous.X) || (previous - offset).Length > .022)
            {
                Warp(offset);
                previous = offset;
            }
            draw.DrawImage(image, Display);
        }

        private static double Weight(double restY)
        {
            return MotionPose.Smooth((HipY - restY) / (HipY - ShoulderY));
        }

        private static double RestY(double y, double pitch)
        {
            if (y >= HipY) return y;
            if (y <= ShoulderY + pitch) return y - pitch;

            // y = rest + pitch * Weight(rest) is monotonic over the shoulder-to-hip span.
            double lower = ShoulderY, upper = HipY;
            for (int i = 0; i < 15; i++)
            {
                double middle = (lower + upper) * .5;
                if (middle + pitch * Weight(middle) < y) lower = middle;
                else upper = middle;
            }
            return (lower + upper) * .5;
        }

        private void Warp(Vector offset)
        {
            Array.Clear(deformed, 0, deformed.Length);
            int sourceWidth = Source.Width * Density;
            int sourceStride = sourceWidth * 4, targetStride = Pixels.Width * 4;

            for (int row = 0; row < Pixels.Height; row++)
            {
                double restY = RestY(Canvas.Y + (row + .5) / Density, offset.Y);
                double sourceY = (restY - Source.Y) * Density - .5;
                int top = (int)Math.Floor(sourceY);
                if (top < 0 || top + 1 >= Source.Height * Density) continue;
                int yWeight = (int)Math.Round((sourceY - top) * 256);
                double shift = (Source.X - Canvas.X + offset.X * Weight(restY)) * Density;
                int first = (int)Math.Ceiling(shift);
                int xWeight = (int)Math.Round((first - shift) * 256);
                int xStart = Math.Max(0, first), xEnd = Math.Min(Pixels.Width, first + sourceWidth - 1);
                int sourceIndex = top * sourceStride + (xStart - first) * 4;
                int targetIndex = row * targetStride + xStart * 4;

                // Interpolate premultiplied color and alpha together to keep the fur edge clean.
                for (int x = xStart; x < xEnd; x++)
                {
                    for (int channel = 0; channel < 4; channel++)
                    {
                        int a = sourceIndex + channel;
                        int b = a + sourceStride;
                        int upper = RestSkin[a] * (256 - xWeight) + RestSkin[a + 4] * xWeight;
                        int lower = RestSkin[b] * (256 - xWeight) + RestSkin[b + 4] * xWeight;
                        deformed[targetIndex + channel] = (byte)((upper * (256 - yWeight) + lower * yWeight + 32768) >> 16);
                    }
                    sourceIndex += 4;
                    targetIndex += 4;
                }
            }
            image.WritePixels(Pixels, deformed, targetStride, 0);
        }

        private static byte[] RenderSource()
        {
            var visual = new DrawingVisual();
            using (DrawingContext draw = visual.RenderOpen())
            {
                draw.PushTransform(new TranslateTransform(-Source.X, -Source.Y));
                KittenArt.DrawSeatedTorso(draw);
                draw.Pop();
            }
            int width = Source.Width * Density, height = Source.Height * Density;
            var bitmap = new RenderTargetBitmap(width, height, Density * 96, Density * 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var data = new byte[width * height * 4];
            bitmap.CopyPixels(data, width * 4, 0);
            return data;
        }
    }
}
