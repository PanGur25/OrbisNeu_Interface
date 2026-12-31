using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    // Small marks which Windows draws only light: arrows, the box of a check box, the circle of a radio button
    internal static class DarkGlyphs
    {
        private const int Size = 13;

        public static void DrawArrow(Graphics g, Rectangle place, bool up, Color color)
        {
            int half = place.Height < 12 ? 2 : 3;
            int x = place.X + place.Width / 2, y = place.Y + (place.Height - half) / 2;

            // rows of points: a small filled triangle comes out crooked
            using (var pen = new Pen(color))
            {
                for (int row = 0; row <= half; row++)
                {
                    int reach = up ? row : half - row;

                    if (reach == 0) g.FillRectangle(pen.Brush, x, y + row, 1, 1);
                    else g.DrawLine(pen, x - reach, y + row, x + reach, y + row);
                }
            }
        }

        // The two buttons of a field with a number. The Paint event of the inner control comes after its own drawing
        public static void PaintSpinner(object sender, PaintEventArgs e)
        {
            if (!Theme.IsDark) return;

            var buttons = (Control)sender;
            Color color = buttons.Enabled ? Theme.FgPrimary : Theme.FgDisabled;
            int half = buttons.Height / 2;

            e.Graphics.Clear(Theme.BgPanel);

            using (var border = new Pen(Theme.Border))
            {
                e.Graphics.DrawRectangle(border, 0, 0, buttons.Width - 1, buttons.Height - 1);
                e.Graphics.DrawLine(border, 0, half, buttons.Width - 1, half);
            }

            DrawArrow(e.Graphics, new Rectangle(0, 0, buttons.Width, half), true, color);
            DrawArrow(e.Graphics, new Rectangle(0, half + 1, buttons.Width, buttons.Height - half - 1), false, color);
        }

        public static void DrawMenuCheck(Graphics g, Rectangle place, Color color)
        {
            using (var back = new SolidBrush(Theme.MenuChecked)) g.FillRectangle(back, place);

            DrawTick(g, new Point(place.X + (place.Width - Size) / 2, place.Y + (place.Height - Size) / 2), color);
        }

        private static void DrawTick(Graphics g, Point corner, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var pen = new Pen(color, 1.8f))
            {
                g.DrawLines(pen, new[] { new Point(corner.X + 3, corner.Y + 6), new Point(corner.X + 5, corner.Y + 9), new Point(corner.X + 10, corner.Y + 3) });
            }

            g.SmoothingMode = SmoothingMode.Default;
        }

        public static void PaintCheckBox(object sender, PaintEventArgs e)
        {
            var box = (CheckBox)sender;

            if (!Theme.IsDark || box.Appearance != Appearance.Normal || !IsAtLeft(box.CheckAlign)) return;

            Rectangle mark = Prepare(e.Graphics, box, box.CheckAlign);
            bool filled = box.CheckState != CheckState.Unchecked;

            using (var back = new SolidBrush(GetFill(box, filled))) e.Graphics.FillRectangle(back, mark);
            using (var border = new Pen(GetBorder(box, filled))) e.Graphics.DrawRectangle(border, mark);

            if (!filled) return;

            if (box.CheckState == CheckState.Checked)
            {
                DrawTick(e.Graphics, mark.Location, Theme.FgPrimary);
                return;
            }

            using (var line = new SolidBrush(Theme.FgPrimary)) e.Graphics.FillRectangle(line, mark.X + 3, mark.Y + 5, 7, 2); // neither on nor off
        }

        public static void PaintRadioButton(object sender, PaintEventArgs e)
        {
            var button = (RadioButton)sender;

            if (!Theme.IsDark || button.Appearance != Appearance.Normal || !IsAtLeft(button.CheckAlign)) return;

            Rectangle mark = Prepare(e.Graphics, button, button.CheckAlign);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (var back = new SolidBrush(GetFill(button, button.Checked))) e.Graphics.FillEllipse(back, mark);
            using (var border = new Pen(GetBorder(button, button.Checked))) e.Graphics.DrawEllipse(border, mark);

            if (button.Checked)
            {
                using (var dot = new SolidBrush(Theme.FgPrimary)) e.Graphics.FillEllipse(dot, mark.X + 3.5f, mark.Y + 3.5f, 5, 5);
            }

            e.Graphics.SmoothingMode = SmoothingMode.Default;
        }

        private static bool IsAtLeft(ContentAlignment align)
        {
            return align == ContentAlignment.MiddleLeft || align == ContentAlignment.TopLeft;
        }

        // Clears the place of the light mark and gives the place of the own one
        private static Rectangle Prepare(Graphics g, Control owner, ContentAlignment align)
        {
            int y = align == ContentAlignment.TopLeft ? 0 : (owner.Height - Size) / 2;

            using (var back = new SolidBrush(owner.BackColor)) g.FillRectangle(back, 0, y - 1, Size + 2, Size + 3);

            return new Rectangle(0, y, Size - 1, Size - 1);
        }

        private static Color GetFill(Control owner, bool filled)
        {
            return !filled ? Theme.BgInput : owner.Enabled ? Theme.Accent : Theme.Border;
        }

        private static Color GetBorder(Control owner, bool filled)
        {
            return !owner.Enabled ? Theme.Border : filled ? Theme.Accent : Theme.FgMuted;
        }
    }
}
