using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    // The slider: its groove, marks and handle. The places are asked from Windows, only the colours are own
    internal sealed class DarkTrackBar : DarkWindow
    {
        private const int WmUser = 0x0400;
        private const int GetTickPlace = WmUser + 15, GetTickCount = WmUser + 16;
        private const int GetHandlePlace = WmUser + 25, GetGroovePlace = WmUser + 26;
        private const int TickLength = 4, TickGap = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct Place
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr w, ref Place place);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l);

        public DarkTrackBar(TrackBar owner) : base(owner)
        {
            EventHandler repaint = delegate { if (Theme.IsDark) owner.Invalidate(); };

            owner.ValueChanged += repaint;
            owner.EnabledChanged += repaint;
            owner.GotFocus += repaint;
            owner.LostFocus += repaint;
        }

        protected override void Paint(Graphics g)
        {
            var bar = (TrackBar)Owner;
            bool upright = bar.Orientation == Orientation.Vertical;
            Rectangle groove = Ask(GetGroovePlace), handle = Ask(GetHandlePlace);

            // of an upright bar Windows gives the groove as if it lay
            if (upright) groove = new Rectangle(groove.Y, groove.X, groove.Height, groove.Width);

            g.Clear(bar.BackColor);

            using (var back = new SolidBrush(Theme.BgInput)) g.FillRectangle(back, groove);
            using (var border = new Pen(Theme.Border)) g.DrawRectangle(border, groove.X, groove.Y, groove.Width - 1, groove.Height - 1);

            if (bar.TickStyle != TickStyle.None) DrawTicks(g, bar, handle, upright);

            using (var fill = new SolidBrush(bar.Enabled ? Theme.Accent : Theme.Border)) g.FillRectangle(fill, handle);
        }

        private void DrawTicks(Graphics g, TrackBar bar, Rectangle handle, bool upright)
        {
            int count = (int)SendMessage(Handle, GetTickCount, IntPtr.Zero, IntPtr.Zero);
            Rectangle groove = Ask(GetGroovePlace);
            int length = groove.Width;

            // so many marks that they would run together to a line tell nothing
            if (count < 2 || count * 3 > length) return;

            using (var pen = new Pen(Theme.FgMuted))
            {
                // the first and the last mark are not among those which Windows tells
                DrawTick(g, pen, bar, handle, upright, groove.X + handle.Width / 2);
                DrawTick(g, pen, bar, handle, upright, groove.Right - handle.Width / 2 - 1);

                for (int i = 0; i < count - 2; i++)
                {
                    DrawTick(g, pen, bar, handle, upright, (int)SendMessage(Handle, GetTickPlace, new IntPtr(i), IntPtr.Zero));
                }
            }
        }

        private static void DrawTick(Graphics g, Pen pen, TrackBar bar, Rectangle handle, bool upright, int at)
        {
            if (bar.TickStyle != TickStyle.TopLeft) DrawMark(g, pen, upright, at, (upright ? handle.Right : handle.Bottom) + TickGap);
            if (bar.TickStyle != TickStyle.BottomRight) DrawMark(g, pen, upright, at, (upright ? handle.X : handle.Y) - TickGap - TickLength);
        }

        private static void DrawMark(Graphics g, Pen pen, bool upright, int at, int from)
        {
            if (upright) g.DrawLine(pen, from, at, from + TickLength - 1, at);
            else g.DrawLine(pen, at, from, at, from + TickLength - 1);
        }

        private Rectangle Ask(int message)
        {
            var place = new Place();

            SendMessage(Handle, message, IntPtr.Zero, ref place);

            return Rectangle.FromLTRB(place.Left, place.Top, place.Right, place.Bottom);
        }
    }
}
