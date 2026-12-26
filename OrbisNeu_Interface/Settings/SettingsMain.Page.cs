using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // The page: rows, scrolling and the list of categories
    public partial class SettingsMain
    {
        private const int NavAllIndex = -1;
        private NavListBox navList;

        // The page is scrolled by us: the bar next to it, the current offset and the wheel hook.
        private VScrollBar pageScrollBar;
        private int scrollOffset;
        // true while the navigation selection is synced from the scroll position.
        private bool syncingNav;

        private void BuildPage()
        {
            tableSections = new TableLayoutPanel();

            // Not Dock.Top: a docked control pins the scroll position of the panel, and every place we
            // set through AutoScrollPosition is thrown away on the next layout pass. Plain children of
            // an auto scrolling panel are placed by hand, see UpdateScrollSize.
            tableSections.Dock = DockStyle.None;
            tableSections.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            tableSections.AutoSize = false;
            tableSections.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
            tableSections.CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
            tableSections.Margin = new Padding(0);
            tableSections.Padding = new Padding(0);
            tableSections.ColumnCount = 1;
            tableSections.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            tableSections.Location = new Point(panelContent.Padding.Left, panelContent.Padding.Top);

            foreach (Section section in sections)
            {
                SectionBox box = new SectionBox();
                box.BoldTitle = section.MainTitle;
                // Standard, not System: only then the .NET group box paints the caption itself and we
                // are able to redraw it bold on top of it.
                box.FlatStyle = FlatStyle.Standard;
                box.Dock = DockStyle.Fill;
                box.AutoSize = false;
                box.Height = 40;
                box.Margin = new Padding(0, 4, 0, 10);
                box.Padding = new Padding(12, 6, 12, 10);
                box.TabStop = false;

                TableLayoutPanel table = new TableLayoutPanel();
                table.Dock = DockStyle.Fill;
                table.AutoSize = false;
                table.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
                table.CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
                table.Margin = new Padding(0);
                table.Padding = new Padding(0);
                table.ColumnCount = 1;
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

                foreach (Setting setting in section.Items)
                {
                    Control row = BuildRow(setting);
                    row.Tag = setting;
                    table.Controls.Add(row);
                }

                box.Controls.Add(table);
                box.Tag = section;
                box.Paint += new PaintEventHandler(OnSectionPaint);
                section.Box = box;
                section.Table = table;

                tableSections.Controls.Add(box);
            }

            panelContent.Controls.Add(tableSections);
        }

        // Builds the row control of one option; this control is what the search hides.
        private Control BuildRow(Setting setting)
        {
            switch (setting.Kind)
            {
                case SettingKind.CheckBox:
                    return BuildCheckRow(setting);

                case SettingKind.Track:
                case SettingKind.TrackBox:
                    return BuildTrackRow(setting, setting.Kind == SettingKind.TrackBox);

                case SettingKind.CheckTrack:
                    return BuildCheckTrackRow(setting);

                case SettingKind.Number:
                    return BuildNumberRow(setting);

                case SettingKind.RadioGroup:
                    return BuildRadioRow(setting);

                case SettingKind.Separator:
                    return BuildSeparatorRow(setting);

                case SettingKind.Mods:
                    modList = new ModListPanel();
                    setting.Row = modList;
                    return modList;
            }

            return BuildCheckRow(setting);
        }

        // A blank line of a section: the row holds nothing but a fixed height, so the options around it
        // stay visible but apart from each other.
        private Control BuildSeparatorRow(Setting setting)
        {
            TableLayoutPanel row = NewRowTable(new ColumnStyle(SizeType.AutoSize));

            Label space = new Label();
            space.AutoSize = false;
            space.Height = SeparatorHeight;
            space.Margin = new Padding(0);
            row.Controls.Add(space, 0, 0);

            setting.Row = row;
            return row;
        }

        // A single check box is wrapped into a row table as well, so every row of the page reserves
        // the same space for the stripe of a search hit.
        private Control BuildCheckRow(Setting setting)
        {
            TableLayoutPanel row = NewRowTable(new ColumnStyle(SizeType.AutoSize));

            CheckBox box = NewCheckBox(setting);
            row.Controls.Add(box, 0, 0);

            setting.Box = box;
            setting.Main = box;
            setting.Row = row;
            return row;
        }

        private Control BuildTrackRow(Setting setting, bool withNumberBox)
        {
            TableLayoutPanel row = withNumberBox
                ? NewRowTable(new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.Absolute, NumberBoxWidth))
                : NewRowTable(new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.Percent, 100));

            Label caption = NewCaption();
            row.Controls.Add(caption, 0, 0);

            TrackBar track = NewTrackBar(setting);
            row.Controls.Add(track, 1, 0);

            if (withNumberBox)
            {
                TextBox number = NewNumberBox(setting);
                row.Controls.Add(number, 2, 0);
                setting.Number = number;
            }
            else
            {
                row.SetColumnSpan(track, 2);
            }

            setting.Caption = caption;
            setting.Track = track;
            setting.Main = track;
            setting.Row = row;
            return row;
        }

        // Auto save and save reminder: the check box prints the minutes and owns the track bar.
        private Control BuildCheckTrackRow(Setting setting)
        {
            TableLayoutPanel row = NewRowTable(new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.Percent, 100));

            CheckBox box = NewCheckBox(setting);
            row.Controls.Add(box, 0, 0);

            TrackBar track = NewTrackBar(setting);
            track.Enabled = false;
            row.Controls.Add(track, 1, 0);
            row.SetColumnSpan(track, 1);

            setting.Box = box;
            setting.Track = track;
            setting.Main = box;
            setting.Row = row;
            return row;
        }

        // Option with only a numeric box (Limit FPS) and a note like "*restart required".
        private Control BuildNumberRow(Setting setting)
        {
            TableLayoutPanel row = NewRowTable(new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.AutoSize));

            Label caption = NewCaption();
            caption.Padding = new Padding(0, 5, 0, 0);
            row.Controls.Add(caption, 0, 0);

            TextBox number = NewNumberBox(setting);
            number.Dock = DockStyle.None;
            number.Width = NumberBoxWidth;
            number.Margin = new Padding(FieldGap, 4, 0, 4);
            row.Controls.Add(number, 1, 0);

            if (setting.HintLocKey != null)
            {
                Label hint = new Label();
                hint.AutoSize = true;
                hint.Text = Localizator.Get(setting.HintLocKey);
                hint.Margin = new Padding(FieldGap, 5, 0, 0);
                row.Controls.Add(hint, 2, 0);
                setting.Hint = hint;
            }

            setting.Caption = caption;
            setting.Number = number;
            setting.Main = number;
            setting.Row = row;
            return row;
        }

        // Option with a group of radio buttons (turn waypoints around when inserting).
        private Control BuildRadioRow(Setting setting)
        {
            TableLayoutPanel row = NewRowTable(new ColumnStyle(SizeType.AutoSize), new ColumnStyle(SizeType.AutoSize));

            Label caption = NewCaption();
            caption.Padding = new Padding(0, 3, 0, 0);
            row.Controls.Add(caption, 0, 0);

            FlowLayoutPanel options = new FlowLayoutPanel();
            options.AutoSize = true;
            options.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            options.FlowDirection = FlowDirection.TopDown;
            options.WrapContents = false;
            options.Margin = new Padding(FieldGap, 2, 0, 0);
            options.Padding = new Padding(0);
            row.Controls.Add(options, 1, 0);

            for (int i = 0; i < setting.RadioKeys.Length; i++)
            {
                RadioButton radio = new RadioButton();
                radio.AutoSize = true;
                radio.Margin = new Padding(0, 2, 24, 2);
                radio.Text = Localizator.Get(setting.RadioKeys[i]);
                radio.Tag = setting;
                radio.CheckedChanged += new EventHandler(OnRadioChanged);
                options.Controls.Add(radio);
                setting.Radios.Add(radio);
            }

            setting.Caption = caption;
            setting.Main = options;
            setting.Row = row;
            return row;
        }

        //========================================= row factories ==========================================

        private static TableLayoutPanel NewRowTable(params ColumnStyle[] columns)
        {
            TableLayoutPanel row = new TableLayoutPanel();
            row.Dock = DockStyle.Fill;
            row.AutoSize = true;
            row.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            row.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
            row.CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
            row.Margin = new Padding(0, 3, 0, 3);
            row.Padding = new Padding(0);
            row.Padding = new Padding(0);
            row.ColumnCount = columns.Length;
            row.RowCount = 1;

            for (int i = 0; i < columns.Length; i++)
            {
                row.ColumnStyles.Add(columns[i]);
            }

            return row;
        }

        private CheckBox NewCheckBox(Setting setting)
        {
            CheckBox box = new CheckBox();
            box.AutoSize = true;
            box.Margin = new Padding(0, 4, 0, 4);
            box.Tag = setting;
            box.CheckedChanged += new EventHandler(OnCheckChanged);
            return box;
        }

        private static Label NewCaption()
        {
            Label caption = new Label();
            caption.AutoSize = true;
            caption.Margin = new Padding(0, 4, FieldGap, 4);
            return caption;
        }

        private TrackBar NewTrackBar(Setting setting)
        {
            PageTrackBar track = new PageTrackBar();
            track.Dock = DockStyle.Fill;
            track.Minimum = setting.Minimum;
            track.Maximum = setting.Maximum;
            track.TickStyle = TickStyle.None;
            track.AutoSize = false;
            track.Height = TrackRowHeight;
            track.Margin = new Padding(0, 3, 0, 3);
            track.Tag = setting;
            track.ValueChanged += new EventHandler(OnTrackChanged);
            return track;
        }

        private TextBox NewNumberBox(Setting setting)
        {
            TextBox number = new TextBox();
            number.Dock = DockStyle.Right;
            number.Width = NumberBoxWidth;
            number.TextAlign = HorizontalAlignment.Right;
            number.Margin = new Padding(0, 4, 0, 4);
            number.Tag = setting;
            number.TextChanged += new EventHandler(OnNumberChanged);
            number.KeyPress += new KeyPressEventHandler(OnNumberKeyPress);
            return number;
        }

        // Stripe on the left edge of every option the search has found. It is drawn on the section
        // box and not on the row itself: the controls of a row always stay to the right of it.
        private void OnSectionPaint(object sender, PaintEventArgs e)
        {
            if (matchBrush == null)
            {
                return;
            }

            Section section = ((Control)sender).Tag as Section;
            if (section == null)
            {
                return;
            }

            for (int i = 0; i < section.Items.Count; i++)
            {
                Setting setting = section.Items[i];

                if (!setting.IsMatch || setting.Row == null || !setting.Row.Visible)
                {
                    continue;
                }

                int top = 0;

                for (Control control = setting.Row; control != null && control != section.Box; control = control.Parent)
                {
                    top += control.Top;
                }

                e.Graphics.FillRectangle(matchBrush, 0, top + 1, MatchStripe, setting.Row.Height - 2);
            }
        }

        // Heights are measured once the window has its real width. Nothing but the width and the font
        // can change a height on this page - the search does not hide rows, and the options that depend
        // on each other only get enabled - so the measuring runs for those two cases only.
        private void RelayoutPage()
        {
            if (relayoutBusy)
            {
                return;
            }

            relayoutBusy = true;

            try
            {
                // Two passes: the bar of the scroll may appear with this height and take a few pixels of
                // the width, and the rows have to be measured for the width they really live in.
                for (int pass = 0; pass < 2; pass++)
                {
                    int width = PageWidth();

                    bool measured = contentHeight != 0 && width == measuredWidth && measuredFont == Font;

                    if (measured || (pass != 0 && width == measuredWidth))
                    {
                        break;
                    }

                    measuredWidth = width;
                    measuredFont = Font;

                    BeginPaintBatch();
                    try
                    {
                        for (int i = 0; i < sections.Count; i++)
                        {
                            UpdateSectionHeight(sections[i]);
                        }

                        UpdateScrollSize();
                    }
                    finally
                    {
                        EndPaintBatch();
                    }
                }
            }
            finally
            {
                relayoutBusy = false;
            }
        }

        // Width the page lives in: the panel without its padding and without the place of the bar. Both
        // the page and the measuring of the heights work from this value.
        private int PageWidth()
        {
            if (panelContent == null)
            {
                return 0;
            }

            int bar = pageScrollBar != null && pageScrollBar.Visible ? pageScrollBar.Width : 0;

            int width = panelContent.ClientSize.Width - panelContent.Padding.Horizontal - bar;

            return width < 100 ? 100 : width;
        }

        // Rows have their own sizes, the boxes and the whole page are measured by hand: AutoSize of
        // nested docking chains is too unpredictable here. The table inside a box is stretched over
        // its box, so its PreferredSize would be circular: the height is summed from the rows.
        private void UpdateSectionHeight(Section section)
        {
            if (section.Table == null || section.Box == null)
            {
                return;
            }

            int height = 0;

            for (int i = 0; i < section.Table.Controls.Count; i++)
            {
                Control row = section.Table.Controls[i];

                if (!row.Visible)
                {
                    continue;
                }

                height += (row.AutoSize ? row.PreferredSize.Height : row.Height) + row.Margin.Vertical;
            }

            if (height < 12)
            {
                height = 12;
            }

            height += section.Box.Padding.Vertical + 8;

            if (section.Box.Height != height)
            {
                section.Box.Height = height;
            }
        }

        //========================================= navigation =============================================

        private void BuildNavigation()
        {
            navList = new NavListBox();
            navList.Dock = DockStyle.Fill;
            navList.DrawItem += new DrawItemEventHandler(OnDrawNavItem);
            navList.SelectedIndexChanged += new EventHandler(OnNavSelectionChanged);
            navList.MouseDown += new MouseEventHandler(OnNavMouseDown);
            panelLeft.Controls.Add(navList);
        }

        // The list is built once per language: searching never changes it.
        private void RefreshNavigation()
        {
            int selected = navList.SelectedIndex;

            syncingNav = true;
            navList.BeginUpdate();
            navList.Items.Clear();

            navList.Items.Add(NavCaption(NavAllIndex, VisibleOptions()));

            for (int i = 0; i < categories.Count; i++)
            {
                navList.Items.Add(NavCaption(i, categories[i].Total));
            }

            navList.EndUpdate();

            navList.SelectedIndex = (selected >= 0 && selected < navList.Items.Count) ? selected : 0;

            syncingNav = false;
            navList.Invalidate();
        }

        private string NavCaption(int categoryIndex, int count)
        {
            string title = categoryIndex == NavAllIndex
                ? Localizator.Get("SETTINGS_ALL")
                : Localizator.Get(categories[categoryIndex].TitleKey);

            return title + "\t(" + count + ")";
        }

        private void OnDrawNavItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= navList.Items.Count)
            {
                return;
            }

            Rectangle bounds = e.Bounds;
            bool selected = (e.State & DrawItemState.Selected) != 0;

            e.Graphics.FillRectangle(new SolidBrush(selected ? Theme.MenuHigh : navList.BackColor), bounds);

            if (selected)
            {
                e.Graphics.FillRectangle(new SolidBrush(Theme.Accent), bounds.Left, bounds.Top + 3, 2, bounds.Height - 7);
            }

            string caption = navList.Items[e.Index].ToString();
            int tab = caption.IndexOf('\t');

            string title = tab >= 0 ? caption.Substring(0, tab) : caption;
            string count = tab >= 0 ? caption.Substring(tab + 1) : "";

            Rectangle textRect = new Rectangle(bounds.Left + 14, bounds.Top, bounds.Width - 18, bounds.Height);
            TextRenderer.DrawText(e.Graphics, title, navList.Font, textRect, Theme.FgPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            if (count.Length != 0)
            {
                Size size = TextRenderer.MeasureText(e.Graphics, count, navList.Font);
                Rectangle countRect = new Rectangle(bounds.Right - size.Width - 12, bounds.Top, size.Width, bounds.Height);
                TextRenderer.DrawText(e.Graphics, count, navList.Font, countRect, Theme.FgMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }

        private void OnNavMouseDown(object sender, MouseEventArgs e)
        {
            int index = navList.IndexFromPoint(e.Location);
            if (index < 0)
            {
                return;
            }

            if (navList.SelectedIndex != index)
            {
                navList.SelectedIndex = index;
            }

            ScrollToSelection();
        }

        private void OnNavSelectionChanged(object sender, EventArgs e)
        {
            if (syncingNav)
            {
                return;
            }
            ScrollToSelection();
        }

        // What the user has chosen stays chosen, even when its section is too close to the end of the page
        // to reach the top.
        private void ScrollToSelection()
        {
            bool wasSyncing = syncingNav;

            syncingNav = true;
            ScrollToCategory(navList.SelectedIndex);
            syncingNav = wasSyncing;
        }

        // The first entry is "All settings", the rest maps to categories[index - 1].
        private void ScrollToCategory(int index)
        {

            if (index <= 0)
            {
                SetScroll(0);
                return;
            }

            if (index > categories.Count)
            {
                return;
            }

            CategoryInfo category = categories[index - 1];
            if (category.Sections.Count == 0)
            {
                return;
            }

            GroupBox target = category.Sections[0].Box;

            SetScroll(ContentOffset(target));
        }

        //==================================== the page and its scroll ====================================

        // The page is scrolled by hand: panelContent keeps AutoScroll off, the page is moved with its
        // Top and the vertical bar next to it is ours. AutoScroll of WinForms was of no use here: the
        // position it reports is updated, but every position we ask it for is thrown away.
        private void BuildScrollBar()
        {
            panelContent.AutoScroll = false;

            pageScrollBar = new VScrollBar();
            pageScrollBar.Dock = DockStyle.Right;
            pageScrollBar.Minimum = 0;
            pageScrollBar.SmallChange = WheelStep;
            pageScrollBar.Scroll += new ScrollEventHandler(OnPageScrollBar);

            panelContent.Controls.Add(pageScrollBar);

            // The page is a plain child and as wide as the panel, so without this it is painted over the
            // bar, and a control painted over a bar eats its mouse clicks as well.
            pageScrollBar.BringToFront();

            // The wheel of the mouse never reaches panelContent: the control under the cursor receives it
            // and keeps it, so the wheel has to be taken away before it is dispatched to any control.
            wheel = new WheelHook(this);
            wheel.Install();

            Disposed += delegate
            {
                if (wheel != null)
                {
                    wheel.Uninstall();
                }
            };
        }

        // The wheel above the page scrolls the page, one notch - three options.
        private void OnMouseWheelOverPage(int notch)
        {
            int lines = notch / 120;

            if (lines == 0)
            {
                lines = notch > 0 ? 1 : -1;
            }

            SetScroll(scrollOffset - lines * WheelStep * WheelLines);
        }

        private void OnPageScrollBar(object sender, ScrollEventArgs e)
        {
            // The bar has one page of place in its Maximum, so its last position means "the very end of
            // the page", and not "one page below the last option".
            SetScroll(e.NewValue);
        }

        // Height of the page together with the range of the scroll: both are ours.
        private void UpdateScrollSize()
        {
            if (tableSections == null)
            {
                return;
            }

            int height = 0;

            foreach (Control control in tableSections.Controls)
            {
                if (control.Visible)
                {
                    height += control.Height + control.Margin.Vertical;
                }
            }

            contentHeight = height;

            if (pageScrollBar != null)
            {
                pageScrollBar.Visible = height > panelContent.ClientSize.Height;
            }

            // The page takes the width of the panel without the place of the bar: the bar is docked to
            // the right inside the padding, and the page must not reach under it.
            int width = PageWidth();

            if (tableSections.Size != new Size(width, height))
            {
                tableSections.Size = new Size(width, height);
            }

            UpdateScrollBar();
            PlacePage();
        }

        private int MaxScroll()
        {
            int last = contentHeight + panelContent.Padding.Vertical - panelContent.ClientSize.Height;

            return last < 0 ? 0 : last;
        }

        private void UpdateScrollBar()
        {
            if (pageScrollBar == null)
            {
                return;
            }

            int last = MaxScroll();
            int view = Math.Max(1, panelContent.ClientSize.Height);

            pageScrollBar.LargeChange = view;
            pageScrollBar.Maximum = last + view - 1;

            if (scrollOffset > last)
            {
                scrollOffset = last;
            }

            if (pageScrollBar.Value != scrollOffset)
            {
                pageScrollBar.Value = scrollOffset;
            }
        }

        // The page sits above its place by the current scroll: that is the whole scrolling.
        private void PlacePage()
        {
            if (tableSections == null)
            {
                return;
            }

            int top = panelContent.DisplayRectangle.Top - scrollOffset;

            if (tableSections.Top != top)
            {
                tableSections.Top = top;
            }
        }

        // Scrolls to the given place of the page and keeps the list on the left in step with it.
        private void SetScroll(int offset)
        {
            int last = MaxScroll();

            if (offset > last)
            {
                offset = last;
            }

            if (offset < 0)
            {
                offset = 0;
            }

            if (scrollOffset == offset)
            {
                return;
            }

            scrollOffset = offset;

            PlacePage();
            SyncNavigation();

            if (pageScrollBar != null && pageScrollBar.Value != scrollOffset)
            {
                pageScrollBar.Value = scrollOffset;
            }
        }

        // Place of a control inside the visible part of the page: negative above its top, greater than
        // the page height below its bottom.
        private int VisibleTop(Control control)
        {
            return control.PointToScreen(Point.Empty).Y - panelContent.PointToScreen(Point.Empty).Y;
        }

        // Place of a control inside the whole page, not only in the part of it we see right now.
        // ScrollControlIntoView is unusable here: it does nothing when the target is taller than the
        // visible part of the page.
        private int ContentOffset(Control control)
        {
            return VisibleTop(control) + scrollOffset;
        }

        // Scrolls to the option we are standing on only when it is really outside of the page.
        private void ScrollToShow(Control control)
        {
            int top = ContentOffset(control);
            int bottom = top + control.Height;

            int first = scrollOffset;
            int last = first + panelContent.ClientSize.Height;

            if (top < first)
            {
                SetScroll(top);
            }
            else if (bottom > last)
            {
                SetScroll(bottom - panelContent.ClientSize.Height);
            }
        }

        private void ScrollToCategory(string category)
        {
            if (string.IsNullOrEmpty(category))
            {
                return;
            }

            // The navigation is normally built by UpdateLang; be ready for a call before that.
            if (navList.Items.Count != categories.Count + 1)
            {
                RefreshNavigation();
            }

            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].Id == category)
                {
                    syncingNav = true;
                    navList.SelectedIndex = i + 1;
                    syncingNav = false;
                    ScrollToSelection();
                    return;
                }
            }
        }

        // Keeps the list on the left in sync with the section the user has scrolled to.
        private void SyncNavigation()
        {
            if (navList == null || syncingNav)
            {
                return;
            }

            int current = 0;

            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].Sections.Count == 0)
                {
                    continue;
                }

                GroupBox box = categories[i].Sections[0].Box;

                // The coordinates of a child of the scrolling panel already carry the scroll shift.
                if (box.Visible && VisibleTop(box) <= 1)
                {
                    current = i + 1;
                }
            }

            // A short last section never reaches the top: at the very end of the page it is the one we look at.
            int lastCategory = categories.FindLastIndex(x => x.Sections.Count != 0);

            if (scrollOffset != 0 && scrollOffset == MaxScroll())
            {
                current = lastCategory + 1;
            }

            if (navList.SelectedIndex != current)
            {
                syncingNav = true;
                navList.SelectedIndex = current;
                syncingNav = false;
            }
        }

        // The navigation list of the settings page: drawn by us, colored by us.
        private class NavListBox : ListBox
        {
            private bool keepingBackground;

            public NavListBox()
            {
                DrawMode = DrawMode.OwnerDrawFixed;
                BorderStyle = BorderStyle.None;
                IntegralHeight = false;
                ItemHeight = 30;
            }

            // ThemeApplier treats a list box like an input box, but the navigation is a panel.
            protected override void OnBackColorChanged(EventArgs e)
            {
                base.OnBackColorChanged(e);

                if (keepingBackground || BackColor == Theme.BgPanel)
                {
                    return;
                }

                keepingBackground = true;
                BackColor = Theme.BgPanel;
                keepingBackground = false;
            }
        }
    }
}
