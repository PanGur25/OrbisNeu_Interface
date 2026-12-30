using System;
using System.Drawing;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // The carried line of the mod list: it goes with the mouse, half transparent. The window takes neither the focus nor
    // the clicks, so the list under it works as before.
    public class DragGhost : Form
    {
        private const int WsExTransparent = 0x20, WsExToolWindow = 0x80, WsExNoActivate = 0x08000000;
        private const int SideSpace = 8;
        private static readonly Size FromCursor = new Size(14, 10);

        private readonly string text;

        public DragGhost(string text, Font font)
        {
            this.text = text;
            Font = font;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;

            Size size = TextRenderer.MeasureText(text, font);
            MinimumSize = Size.Empty;
            ClientSize = new Size(size.Width + 2 * SideSpace, size.Height + SideSpace);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= WsExTransparent | WsExToolWindow | WsExNoActivate;
                return parameters;
            }
        }

        // Paler where the line cannot be put
        public void Follow(Point cursor, bool allowed)
        {
            double opacity = allowed ? 0.9 : 0.45;

            Location = cursor + FromCursor;

            if (Opacity != opacity)
            {
                Opacity = opacity;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle all = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);

            e.Graphics.Clear(Theme.BgInput);

            using (Pen border = new Pen(Theme.Accent))
            {
                e.Graphics.DrawRectangle(border, all);
            }

            TextRenderer.DrawText(e.Graphics, text, Font, all, Theme.FgPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
