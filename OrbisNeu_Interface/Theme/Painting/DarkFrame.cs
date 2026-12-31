using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    // The frame around fields and lists: Windows draws it light and in several kinds, here it is the same everywhere
    internal sealed class DarkFrame : NativeWindow
    {
        private const int WmNcPaint = 0x0085;
        private const int WsBorder = 0x00800000, WsExClientEdge = 0x0200;
        private const int GwlStyle = -16, GwlExStyle = -20;

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        private readonly Control owner;

        public DarkFrame(Control owner)
        {
            this.owner = owner;

            if (owner.IsHandleCreated) AssignHandle(owner.Handle);

            owner.HandleCreated += delegate { AssignHandle(owner.Handle); };
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            if (m.Msg == WmNcPaint && Theme.IsDark) Draw();
        }

        private void Draw()
        {
            int width = (GetWindowLong(Handle, GwlExStyle) & WsExClientEdge) != 0 ? 2
                : (GetWindowLong(Handle, GwlStyle) & WsBorder) != 0 ? 1 : 0;

            if (width == 0) return;

            IntPtr hdc = GetWindowDC(Handle);

            if (hdc == IntPtr.Zero) return;

            try
            {
                using (Graphics g = Graphics.FromHdc(hdc))
                using (var outer = new Pen(Theme.Border))
                using (var inner = new Pen(owner.BackColor))
                {
                    for (int i = 0; i < width; i++)
                    {
                        g.DrawRectangle(i == 0 ? outer : inner, i, i, owner.Width - 1 - 2 * i, owner.Height - 1 - 2 * i);
                    }
                }
            }
            finally
            {
                ReleaseDC(Handle, hdc);
            }
        }
    }
}
