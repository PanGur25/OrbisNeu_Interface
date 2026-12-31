using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    // The closed list: frame, chosen text and the button with the arrow. The items of the open list are drawn by ThemeApplier
    internal sealed class DarkComboBox : DarkWindow
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ComboBoxInfo
        {
            public int Size;
            public int ItemLeft, ItemTop, ItemRight, ItemBottom;
            public int ButtonLeft, ButtonTop, ButtonRight, ButtonBottom;
            public int ButtonState;
            public IntPtr Combo, Edit, List;
        }

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr hwnd, ref ComboBoxInfo info);

        public DarkComboBox(ComboBox owner) : base(owner)
        {
            // Windows draws some of these changes at once and past WM_PAINT
            EventHandler repaint = delegate { if (Theme.IsDark) owner.Invalidate(); };

            owner.GotFocus += repaint;
            owner.LostFocus += repaint;
            owner.EnabledChanged += repaint;
            owner.SelectedIndexChanged += repaint;
            owner.DropDownClosed += repaint;
            owner.MouseEnter += repaint;
            owner.MouseLeave += repaint;
        }

        // The window of the open list, it has a scroll bar of its own
        public static IntPtr GetList(ComboBox combo)
        {
            var info = new ComboBoxInfo { Size = Marshal.SizeOf(typeof(ComboBoxInfo)) };

            return GetComboBoxInfo(combo.Handle, ref info) ? info.List : IntPtr.Zero;
        }

        protected override void Paint(Graphics g)
        {
            var combo = (ComboBox)Owner;
            Rectangle area = combo.ClientRectangle;
            int width = SystemInformation.VerticalScrollBarWidth;
            var button = new Rectangle(area.Right - width - 1, area.Y + 1, width, area.Height - 2);
            Color text = combo.Enabled ? Theme.FgPrimary : Theme.FgDisabled;

            g.Clear(combo.Enabled ? Theme.BgInput : Theme.BgPanel);

            using (var back = new SolidBrush(Theme.BgPanel)) g.FillRectangle(back, button);
            DarkGlyphs.DrawArrow(g, button, false, text);

            using (var border = new Pen(combo.Focused ? Theme.Accent : Theme.Border))
            {
                g.DrawRectangle(border, area.X, area.Y, area.Width - 1, area.Height - 1);
            }

            if (combo.DropDownStyle != ComboBoxStyle.DropDownList) return; // the text stands in a field of its own

            var place = new Rectangle(area.X + 4, area.Y, button.X - area.X - 5, area.Height);

            TextRenderer.DrawText(g, combo.SelectedIndex >= 0 ? combo.GetItemText(combo.SelectedItem) : combo.Text, combo.Font, place, text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }
}
