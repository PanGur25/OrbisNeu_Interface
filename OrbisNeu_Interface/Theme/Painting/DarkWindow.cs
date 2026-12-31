using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    // A control of Windows which paints itself and does not ask WinForms, so its Paint event never comes.
    // In the dark theme its painting is replaced here; in the light one everything goes to Windows as before.
    internal abstract class DarkWindow : NativeWindow
    {
        private const int WmPaint = 0x000F, WmEraseBackground = 0x0014, WmPrintClient = 0x0318;

        [StructLayout(LayoutKind.Sequential)]
        private struct PaintStruct
        {
            public IntPtr Hdc;
            public int Erase, Left, Top, Right, Bottom, Restore, IncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Reserved;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintStruct paint);

        [DllImport("user32.dll")]
        private static extern bool EndPaint(IntPtr hwnd, ref PaintStruct paint);

        protected readonly Control Owner;

        protected DarkWindow(Control owner)
        {
            Owner = owner;

            if (owner.IsHandleCreated) AssignHandle(owner.Handle);

            // WinForms makes the window anew when some properties change
            owner.HandleCreated += delegate { AssignHandle(owner.Handle); };
        }

        protected abstract void Paint(Graphics g);

        protected override void WndProc(ref Message m)
        {
            if (Theme.IsDark)
            {
                switch (m.Msg)
                {
                    case WmEraseBackground:
                        m.Result = new IntPtr(1);
                        return;

                    case WmPrintClient:
                        PaintTo(m.WParam);
                        return;

                    case WmPaint:
                        PaintStruct paint;
                        IntPtr hdc = BeginPaint(Handle, out paint);

                        try { PaintTo(hdc); }
                        finally { EndPaint(Handle, ref paint); }
                        return;
                }
            }

            base.WndProc(ref m);
        }

        private void PaintTo(IntPtr hdc)
        {
            Rectangle area = Owner.ClientRectangle;

            if (hdc == IntPtr.Zero || area.Width <= 0 || area.Height <= 0) return;

            using (BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(hdc, area))
            {
                Paint(buffer.Graphics);
                buffer.Render(hdc);
            }
        }
    }
}
