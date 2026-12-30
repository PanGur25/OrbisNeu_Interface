using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SpacerUnion
{
    /// <summary>
    /// Moves a window once per frame of the screen while it is dragged. Windows moves it with every event of the
    /// mouse, up to 1000 times a second, and each time tells the desktop the new place of every control inside.
    /// With more than a hundred controls the desktop falls behind and the whole screen, the cursor too, gets slow.
    /// The waiting loses nothing: the events of that time are joined, and the last place of the mouse counts.
    /// </summary>
    public sealed class SmoothMove : NativeWindow
    {
        private const int WM_MOVING = 0x0216;

        // Returns with the next frame of the desktop, at once if there is no composition
        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        private SmoothMove(Form form)
        {
            form.HandleCreated += (sender, e) => AssignHandle(form.Handle);
            form.HandleDestroyed += (sender, e) => ReleaseHandle();

            if (form.IsHandleCreated) AssignHandle(form.Handle);
        }

        public static void Attach(Form form)
        {
            new SmoothMove(form);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOVING) DwmFlush();

            base.WndProc(ref m);
        }
    }
}
