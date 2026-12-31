using System.Drawing;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    // The heads of the tabs and the frame around the page
    internal sealed class DarkTabControl : DarkWindow
    {
        private const int AccentHeight = 2;

        public DarkTabControl(TabControl owner) : base(owner) { }

        protected override void Paint(Graphics g)
        {
            var tabs = (TabControl)Owner;

            g.Clear(Theme.BgPanel);

            using (var border = new Pen(Theme.Border))
            {
                Rectangle page = tabs.DisplayRectangle;

                page.Inflate(1, 1);
                g.DrawRectangle(border, page.X, page.Y, page.Width - 1, page.Height - 1);

                for (int i = 0; i < tabs.TabCount; i++)
                {
                    if (i != tabs.SelectedIndex) DrawHead(g, border, tabs, i, false);
                }

                if (tabs.SelectedIndex >= 0) DrawHead(g, border, tabs, tabs.SelectedIndex, true);
            }
        }

        private static void DrawHead(Graphics g, Pen border, TabControl tabs, int index, bool selected)
        {
            Rectangle head = tabs.GetTabRect(index);

            using (var back = new SolidBrush(selected ? Theme.MenuHigh : Theme.BgPanel)) g.FillRectangle(back, head);

            g.DrawRectangle(border, head.X, head.Y, head.Width - 1, head.Height - 1);

            if (selected)
            {
                using (var accent = new SolidBrush(Theme.Accent)) g.FillRectangle(accent, head.X, head.Y, head.Width, AccentHeight);
            }

            TextRenderer.DrawText(g, tabs.TabPages[index].Text, tabs.Font, head, tabs.Enabled ? Theme.FgPrimary : Theme.FgDisabled,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }
}
