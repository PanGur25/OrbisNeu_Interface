using System;
using System.Drawing;
using System.Windows.Forms;

namespace SpacerUnion
{
    /// <summary>
    /// The names of the toolbar buttons, right under their button. The standard ones appear under the cursor
    /// with the whole height of its picture between them, so they seem to belong to nothing.
    /// </summary>
    public sealed class ToolbarTips
    {
        private const int DELAY = 400;
        private const int SHOW_TIME = 5000;
        private const int GAP = 2;

        private readonly ToolStrip strip;
        private readonly ToolTip tip = new ToolTip { ShowAlways = true };
        private readonly Timer timer = new Timer { Interval = DELAY };
        private ToolStripItem current;

        public ToolbarTips(ToolStrip strip)
        {
            this.strip = strip;
            strip.ShowItemToolTips = false;

            foreach (ToolStripItem item in strip.Items)
            {
                item.MouseEnter += (sender, e) => Wait((ToolStripItem)sender);
                item.MouseLeave += (sender, e) => Hide();
                item.MouseDown += (sender, e) => Hide();
            }

            timer.Tick += (sender, e) => Show();
            strip.Disposed += (sender, e) => { timer.Dispose(); tip.Dispose(); };
        }

        private void Wait(ToolStripItem item)
        {
            Hide();
            current = item;
            timer.Start();
        }

        private void Hide()
        {
            timer.Stop();
            current = null;
            tip.Hide(strip);
        }

        private void Show()
        {
            timer.Stop();

            if (current == null || string.IsNullOrEmpty(current.Text) || !strip.Visible) return;

            tip.Show(current.Text, strip, new Point(current.Bounds.Left, current.Bounds.Bottom + GAP), SHOW_TIME);
        }
    }
}
