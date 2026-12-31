using System.Drawing;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    public class DarkToolStripRenderer : ToolStripProfessionalRenderer
    {
        public DarkToolStripRenderer() : base(new DarkColors())
        {
            RoundedEdges = false; // the corners would be drawn light
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            // a white line would be drawn above the bar of the state
            if (!(e.ToolStrip is StatusStrip)) base.OnRenderToolStripBorder(e);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.FgPrimary : Theme.FgDisabled;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.FgPrimary;
            base.OnRenderArrow(e);
        }

        // the mark of a switched on menu item is a black picture
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            DarkGlyphs.DrawMenuCheck(e.Graphics, e.ImageRectangle, e.Item.Enabled ? Theme.FgPrimary : Theme.FgDisabled);
        }

        private class DarkColors : ProfessionalColorTable
        {
            public override Color MenuItemSelected               { get { return Theme.MenuHigh; } }
            public override Color MenuItemBorder                 { get { return Theme.Border; } }
            public override Color MenuItemSelectedGradientBegin  { get { return Theme.MenuHigh; } }
            public override Color MenuItemSelectedGradientEnd    { get { return Theme.MenuHigh; } }
            public override Color MenuItemPressedGradientBegin   { get { return Theme.BgPanel; } }
            public override Color MenuItemPressedGradientEnd     { get { return Theme.BgPanel; } }
            public override Color MenuStripGradientBegin         { get { return Theme.BgPanel; } }
            public override Color MenuStripGradientEnd           { get { return Theme.BgPanel; } }
            public override Color MenuBorder                     { get { return Theme.Border; } }
            public override Color ToolStripBorder                { get { return Theme.Border; } }
            public override Color ToolStripGradientBegin         { get { return Theme.BgPanel; } }
            public override Color ToolStripGradientEnd           { get { return Theme.BgPanel; } }
            public override Color ToolStripGradientMiddle        { get { return Theme.BgPanel; } }
            public override Color ToolStripDropDownBackground    { get { return Theme.BgPanel; } }
            public override Color ImageMarginGradientBegin       { get { return Theme.BgPanel; } }
            public override Color ImageMarginGradientEnd         { get { return Theme.BgPanel; } }
            public override Color ImageMarginGradientMiddle      { get { return Theme.BgPanel; } }
            public override Color SeparatorDark                  { get { return Theme.Border; } }
            public override Color SeparatorLight                 { get { return Theme.Border; } }
            public override Color StatusStripGradientBegin       { get { return Theme.BgPanel; } }
            public override Color StatusStripGradientEnd         { get { return Theme.BgPanel; } }
            public override Color ButtonSelectedHighlight        { get { return Theme.MenuHigh; } }
            public override Color ButtonSelectedHighlightBorder  { get { return Theme.Border; } }
            public override Color ButtonCheckedHighlight         { get { return Theme.MenuHigh; } }
            public override Color ButtonCheckedGradientBegin     { get { return Theme.MenuChecked; } }
            public override Color ButtonCheckedGradientMiddle    { get { return Theme.MenuChecked; } }
            public override Color ButtonCheckedGradientEnd       { get { return Theme.MenuChecked; } }
            public override Color ButtonSelectedGradientBegin    { get { return Theme.MenuHigh; } }
            public override Color ButtonSelectedGradientMiddle   { get { return Theme.MenuHigh; } }
            public override Color ButtonSelectedGradientEnd      { get { return Theme.MenuHigh; } }
            public override Color ButtonPressedGradientBegin     { get { return Theme.MenuChecked; } }
            public override Color ButtonPressedGradientMiddle    { get { return Theme.MenuChecked; } }
            public override Color ButtonPressedGradientEnd       { get { return Theme.MenuChecked; } }
            public override Color ButtonSelectedBorder           { get { return Theme.Accent; } }
            public override Color OverflowButtonGradientBegin    { get { return Theme.BgPanel; } }
            public override Color OverflowButtonGradientMiddle   { get { return Theme.BgPanel; } }
            public override Color OverflowButtonGradientEnd      { get { return Theme.BgPanel; } }
            public override Color GripDark                       { get { return Theme.FgMuted; } }
            public override Color GripLight                      { get { return Theme.BgPanel; } }
            public override Color CheckBackground                { get { return Theme.MenuHigh; } }
            public override Color CheckSelectedBackground        { get { return Theme.MenuHigh; } }
            public override Color CheckPressedBackground         { get { return Theme.MenuHigh; } }
        }
    }
}
