using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SpacerUnion
{
    /// <summary>
    /// Icon of the gizmo button: arrows inside a ring of rotation, in one colour like the other buttons.
    /// It is stored as shapes, not as a picture, so it stays sharp at any size of the toolbar.
    /// The shapes are given in a field of 16 x 16 units.
    /// </summary>
    internal static class GizmoIcon
    {
        private const float Units = 16f;
        private const float LineWidth = 0.9f;

        private static readonly PointF Center = new PointF(5.5f, 10.5f);

        public static Bitmap Create(int size, Color color)
        {
            var bitmap = new Bitmap(size, size);

            using (var g = Graphics.FromImage(bitmap))
            using (var pen = new Pen(color, LineWidth))
            using (var brush = new SolidBrush(color))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(size / Units, size / Units);

                Arrow(g, pen, brush, new PointF(5.5f, 0.5f));
                Arrow(g, pen, brush, new PointF(15.5f, 10.5f));
                Arrow(g, pen, brush, new PointF(0.7f, 15.3f));

                // a quarter of the ring between the arrows up and right
                g.DrawArc(pen, Center.X - 7f, Center.Y - 7f, 14f, 14f, -72f, 54f);
            }

            return bitmap;
        }

        private static void Arrow(Graphics g, Pen pen, Brush brush, PointF tip)
        {
            const float HeadLength = 3f;
            const float HeadHalfWidth = 1.5f;

            float dx = tip.X - Center.X, dy = tip.Y - Center.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            dx /= length;
            dy /= length;

            var neck = new PointF(tip.X - dx * HeadLength, tip.Y - dy * HeadLength);

            g.DrawLine(pen, Center, neck);
            g.FillPolygon(brush, new[]
            {
                tip,
                new PointF(neck.X - dy * HeadHalfWidth, neck.Y + dx * HeadHalfWidth),
                new PointF(neck.X + dy * HeadHalfWidth, neck.Y - dx * HeadHalfWidth)
            });
        }
    }
}
