using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // Unified settings window that replaces the old "Camera settings", "Vobs settings" and
    // "Misc settings" dialogs.
    //
    // The page is generated from the catalog (SettingsMain.Catalog.cs): every option becomes a row
    // and every row knows how to read and write its value through the C++ settings stack. The search
    // box filters options of ALL categories at once, the list on the left only scrolls the page.
    public partial class SettingsMain : Form
    {
        // Category ids MainForm opens the page at (Settings -> Camera / Vobs / Misc).
        public const string CategoryCamera = CAT_CAMERA;
        public const string CategoryVobs = CAT_VOBS;
        public const string CategoryMisc = CAT_MISC;

        private const int TrackRowHeight = 26;
        private const int NumberBoxWidth = 74;
        private const int FieldGap = 12;

        private readonly List<Setting> settings = new List<Setting>();
        private readonly Dictionary<string, Setting> byKey = new Dictionary<string, Setting>();
        private readonly List<CategoryInfo> categories = new List<CategoryInfo>();
        private readonly List<Section> sections = new List<Section>();
        private int matchIndex = -1;
        private SolidBrush matchBrush;

        private TableLayoutPanel tableSections;
        private ModListPanel modList;

        // Height of the whole page, measured by us: the scroll range is taken from it (see SetScroll).
        private int contentHeight;
        private WheelHook wheel;

        // One notch of the mouse wheel walks three options of the page.
        private const int WheelStep = 24;
        private const int WheelLines = 3;

        // A blank line between unrelated options of one section.
        private const int SeparatorHeight = 16;
        private bool placeholderShown;

        // Place of the search field inside its frame: measured once, -1 means "not measured yet".
        private int searchFieldTop = -1;

        // true while values are read from the core: value changed handlers must not write back.
        private bool loading;
        // true once LoadSettings() has run: without real values ApplyAll() would push stale defaults.
        private bool loaded;

        // Width and font the page was measured for: -1 means "measuring is needed again".
        private int measuredWidth = -1;
        private Font measuredFont;

        // true while a measuring pass runs or one is queued behind a burst of resize messages.
        private bool relayoutBusy;
        private bool relayoutQueued;

        //======================================== paint batching ============================================

        // Every property we set invalidates its control, so a batch of them makes the page paint itself
        // over and over while it is still incomplete. Redraw is switched off for the time of a batch -
        // SuspendLayout does not help here, it stops layout but not painting.

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        private const int WmSetRedraw = 0x000B;

        // WM_SETREDRAW turns the children off together with the window, and an ordinary Invalidate() to
        // the parent does not reach them - the page would stay half empty. Only RedrawWindow with
        // RDW_ALLCHILDREN paints every control of the window. RDW_UPDATENOW is what makes the controls
        // paint themselves right away: RDW_ERASENOW only erases the places, and everything that draws
        // itself (the buttons of the search, the list on the left, the stripes of the matches) would
        // stand there empty until some other reason finally painted it.
        private const uint RedrawEverything = 0x0001 /* RDW_INVALIDATE */ | 0x0004 /* RDW_ERASE */
            | 0x0080 /* RDW_ALLCHILDREN */ | 0x0100 /* RDW_UPDATENOW */ | 0x0400 /* RDW_FRAME */;

        private int paintLock;
        private bool paintSuspended;

        // Batches may nest (opening the page reads values, which repaints rows), only the outermost one
        // touches the window.
        private void BeginPaintBatch()
        {
            paintLock++;

            if (paintLock != 1 || paintSuspended || !IsHandleCreated)
            {
                return;
            }

            paintSuspended = true;
            SendMessage(Handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
        }

        private void EndPaintBatch()
        {
            if (paintLock > 0)
            {
                paintLock--;
            }

            if (paintLock != 0 || !paintSuspended)
            {
                return;
            }

            paintSuspended = false;

            if (!IsHandleCreated)
            {
                return;
            }

            SendMessage(Handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);

            // Everything the batch invalidated is marked again, this time for the whole window with all
            // its controls: without RDW_ALLCHILDREN the left list, the buttons and the bottom bar stayed
            // unpainted.
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RedrawEverything);
        }

        // One measuring pass of the whole page instead of one per message of a resize drag.
        private void QueueRelayout()
        {
            measuredWidth = -1;

            if (relayoutQueued || !IsHandleCreated)
            {
                return;
            }

            relayoutQueued = true;

            BeginInvoke(new MethodInvoker(delegate
            {
                relayoutQueued = false;
                RelayoutPage();
            }));
        }

        public SettingsMain()
        {
            InitializeComponent();

            settings.AddRange(BuildCatalog());
            foreach (Setting setting in settings)
            {
                byKey[setting.Key] = setting;
            }

            CollectCategories();
            BuildPage();
            BuildScrollBar();
            BuildNavigation();
            UseCenteredSearchBox();
            SetupSearchBox();
            WireFormEvents();
            LayoutSearchRow();

            UpdateLang();
            ApplyCustomTheme();
            UpdateDependencies();
        }

        //=========================================== public API ===========================================

        // Opens the page. category may be null (whole page) or one of the CAT_... constants.
        public void ShowSettings(string category)
        {
            BeginPaintBatch();
            try
            {
                LoadSettings();

                Show();
                BringToFront();

                RelayoutPage();

                // The page keeps its scroll while hidden, so a plain open would land where the
                // previous session left it. Opened without a category we start at the top again;
                // opened with a category we jump to it like before.
                if (string.IsNullOrEmpty(category))
                {
                    SetScroll(0);
                }
                else
                {
                    ScrollToCategory(category);
                }
            }
            finally
            {
                EndPaintBatch();
            }
        }

        // Value of a boolean option, used by other classes (CProperty, MainForm).
        public bool GetFlag(string key)
        {
            Setting setting;
            if (byKey.TryGetValue(key, out setting))
            {
                return setting.Flag;
            }
            return false;
        }

        public int GetValue(string key)
        {
            Setting setting;
            if (byKey.TryGetValue(key, out setting))
            {
                return setting.Value;
            }
            return 0;
        }

        // Reads every option from the core and shows it on the page.
        public void LoadSettings()
        {
            loading = true;

            BeginPaintBatch();
            try
            {
                foreach (Setting setting in settings)
                {
                    ReadValue(setting);
                }

                foreach (Setting setting in settings)
                {
                    SyncCaption(setting);
                }
            }
            finally
            {
                EndPaintBatch();
                loading = false;
            }

            loaded = true;

            UpdateDependencies();

            // Interface reaction the old MiscSettingsWin.LoadSettings() showed on start up.
            if (OrbisNeu.form != null)
            {
                OrbisNeu.form.ApplyStatusBarVisibility(GetFlag("showStatusBar"));
            }

            UpdateSearch();
        }

        // Writes the changed options back to the core (Apply button and closing the window). An option
        // nobody touched is not written: the core has to hear only what really differs.
        public void ApplyAll()
        {
            foreach (Setting setting in settings)
            {
                if (!setting.Dirty)
                {
                    continue;
                }

                PushValue(setting, false);
                setting.Dirty = false;
            }
        }

        // Fills all captions of the page with the current language.
        public void UpdateLang()
        {
            BeginPaintBatch();
            try
            {
                UpdateLangCaptions();
            }
            finally
            {
                EndPaintBatch();
            }

            // Captions of another language are wider or shorter, so the docked panels moved their controls
            // about, and the places they left behind still show the picture of the previous language. The
            // window has to be laid out and painted over from head to toe.
            RefreshWholeWindow();
        }

        // Lays the window out again and paints every control of it.
        private void RefreshWholeWindow()
        {
            if (IsDisposed || !IsHandleCreated || !Visible)
            {
                return;
            }

            LayoutTree(this);

            Invalidate(true);

            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RedrawEverything);
        }

        // Every container of the window lays out again, the deepest ones first, so that another language
        // never leaves a control on the place the previous language had given it.
        private static void LayoutTree(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control.HasChildren)
                {
                    LayoutTree(control);
                }
            }

            parent.PerformLayout();
        }

        private void UpdateLangCaptions()
        {
            Text = Localizator.Get("WIN_SETTINGS_MAIN");
            buttonApply.Text = Localizator.Get("BTN_APPLY");
            labelApplyHint.Text = Localizator.Get("SETTINGS_APPLY_HINT");
            buttonClearSearch.Text = ClearGlyph;

            searchPlaceholder = Localizator.Get("SETTINGS_SEARCH_HINT");
            if (placeholderShown)
            {
                textBoxSearch.Text = searchPlaceholder;
            }

            foreach (Section section in sections)
            {
                section.Box.Text = Localizator.Get(section.TitleKey);
            }

            foreach (Setting setting in settings)
            {
                // Hidden options and blank lines have no caption at all.
                if (!IsOption(setting))
                {
                    continue;
                }

                for (int i = 0; i < setting.Radios.Count; i++)
                {
                    setting.Radios[i].Text = Localizator.Get(setting.RadioKeys[i]);
                }

                if (setting.Hint != null)
                {
                    setting.Hint.Text = Localizator.Get(setting.HintLocKey);
                }

                SyncCaption(setting);
            }

            modList.UpdateLang();

            BuildSearchText();

            // The list on the left is only rebuilt here: the search never touches it.
            RefreshNavigation();
            UpdateSearch();

            // Another language means other captions, and the heights of the page are measured from them.
            measuredWidth = -1;
            RelayoutPage();
        }

        //============================================ build page ==========================================

        private void CollectCategories()
        {
            foreach (Setting setting in settings)
            {
                // A hidden option keeps its place in the catalog, but the page never hears of it: no box,
                // no row, no place in the height of the page.
                if (setting.Hidden)
                {
                    continue;
                }

                CategoryInfo category = FindCategory(setting.Category);
                Section section = FindSection(category, setting);
                section.Items.Add(setting);
            }

            // The first box of a category is its main one: "Camera", "Vobs settings", "Misc settings".
            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].Sections.Count != 0)
                {
                    categories[i].Sections[0].MainTitle = true;
                }
            }
        }

        private CategoryInfo FindCategory(string id)
        {
            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i].Id == id)
                {
                    return categories[i];
                }
            }

            CategoryInfo category = new CategoryInfo();
            category.Id = id;
            category.TitleKey = CategoryTitleKey(id);
            categories.Add(category);
            return category;
        }

        private Section FindSection(CategoryInfo category, Setting setting)
        {
            string titleKey = SectionTitleKey(setting);

            for (int i = 0; i < category.Sections.Count; i++)
            {
                if (category.Sections[i].TitleKey == titleKey)
                {
                    return category.Sections[i];
                }
            }

            Section section = new Section();
            section.Category = category.Id;
            section.TitleKey = titleKey;
            category.Sections.Add(section);
            sections.Add(section);
            return section;
        }

        private static string CategoryTitleKey(string category)
        {
            switch (category)
            {
                case CAT_CAMERA: return "WIN_CONTROLCAM_TEXT";
                case CAT_VOBS: return "WIN_CONTROLSET_TEXT";
                case CAT_MODS: return "MODS_TITLE";
                default: return "WIN_MISC_SET";
            }
        }

        // A category without subgroups gets a single box titled with the category name.
        private static string SectionTitleKey(Setting setting)
        {
            if (setting.Group.Length == 0)
            {
                return CategoryTitleKey(setting.Category);
            }
            return setting.Group;
        }

        // The multiplication sign is available in every UI font, a "cross" glyph often is not.
        private static string ClearGlyph
        {
            get { return "\u00d7"; }
        }

        private string Query
        {
            get
            {
                if (placeholderShown)
                {
                    return "";
                }
                return textBoxSearch.Text.Trim();
            }
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && !textBoxSearch.Focused)
            {
                CloseWindow();
            }
        }

        private void OnFormClosingWindow(object sender, FormClosingEventArgs e)
        {
            // Closing hides the page: the editor itself is closed through MainForm.
            CloseWindow();
            e.Cancel = true;
        }

        private void CloseWindow()
        {
            if (loaded)
            {
                ApplyAll();
            }
            else
            {
                LoadSettings();
            }

            // Next time the page opens it is shown without the marks of the previous search.
            if (Query.Length != 0)
            {
                ClearSearch();
            }

            Hide();
        }

        //============================================== theme ==============================================

        // Colors of the parts ThemeApplier does not know about: the search field, the navigation list,
        // secondary labels. Called after ThemeApplier has done its work.
        private void ApplyCustomTheme()
        {
            BeginPaintBatch();
            try
            {
                ApplyCustomThemeColors();
            }
            finally
            {
                EndPaintBatch();
            }
        }

        private void ApplyCustomThemeColors()
        {
            BackColor = Theme.BgPanel;
            panelLeft.BackColor = Theme.BgPanel;
            panelBottom.BackColor = Theme.BgPanel;
            panelSearchHost.BackColor = Theme.BgPanel;
            panelContent.BackColor = Theme.BgPanel;

            panelSearch.BackColor = Theme.BgInput;
            textBoxSearch.BackColor = Theme.BgInput;
            textBoxSearch.ForeColor = placeholderShown ? Theme.FgMuted : Theme.FgPrimary;

            foreach (Button button in new Button[] { buttonClearSearch, buttonSearchPrev, buttonSearchNext })
            {
                button.BackColor = Theme.BgInput;
                button.FlatAppearance.MouseOverBackColor = Theme.MenuHigh;
                button.FlatAppearance.MouseDownBackColor = Theme.Accent;
            }

            matchStripeColor = Theme.IsDark ? Color.FromArgb(0x6F, 0xB8, 0x6F) : Color.FromArgb(0x2E, 0x7D, 0x32);

            if (matchBrush != null)
            {
                matchBrush.Dispose();
            }

            matchBrush = new SolidBrush(matchStripeColor);

            labelApplyHint.ForeColor = Theme.FgMuted;
            labelSearchInfo.ForeColor = Theme.FgMuted;

            tableSearchRow.BackColor = Theme.BgPanel;
            panelSearchButtons.BackColor = Theme.BgPanel;

            if (tableSections != null)
            {
                tableSections.BackColor = Theme.BgPanel;
            }

            if (navList != null)
            {
                navList.BackColor = Theme.BgPanel;
                navList.Invalidate();
            }

            foreach (Setting setting in settings)
            {
                SetBackground(setting.Row, Theme.BgPanel);
                SetBackground(setting.Box, Theme.BgPanel);
                SetBackground(setting.Caption, Theme.BgPanel);
                SetBackground(setting.Main, Theme.BgPanel);

                for (int i = 0; i < setting.Radios.Count; i++)
                {
                    SetBackground(setting.Radios[i], Theme.BgPanel);
                }

                if (setting.Hint != null && setting.Hint.ForeColor != Theme.FgMuted)
                {
                    setting.Hint.ForeColor = Theme.FgMuted;
                }
            }

            modList.ApplyThemeColors();

            for (int i = 0; i < sections.Count; i++)
            {
                SetBackground(sections[i].Box, Theme.BgPanel);
            }

            // The option we are standing on keeps its background after a theme switch.
            if (matchIndex >= 0 && matchIndex < matches.Count)
            {
                SetRowBackground(matches[matchIndex], MatchBackground);
            }
        }

        // A color is assigned only when it differs from the one the control has: every assignment makes
        // the control and all its children paint again, and the page has a thousand of them.
        private static void SetBackground(Control control, Color color)
        {
            if (control != null && !control.IsDisposed && control.BackColor != color)
            {
                control.BackColor = color;
            }
        }

        // Group box of one section of the page. The title of the main section of a category ("Camera",
        // "Vobs settings", "Misc settings") is printed bold: the native group box can only do that
        // over its whole text, so the title is painted by hand over the one the control drew.
        private class SectionBox : GroupBox
        {
            public bool BoldTitle;

            private Font titleFont;

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);

                if (!BoldTitle || Text.Length == 0)
                {
                    return;
                }

                const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.SingleLine;

                Size normal = TextRenderer.MeasureText(e.Graphics, Text, Font, Size.Empty, flags);

                // Cover the title the control has drawn with its own background color.
                e.Graphics.FillRectangle(new SolidBrush(BackColor), new Rectangle(0, 0, normal.Width + 16, Font.Height + 6));

                if (titleFont == null)
                {
                    titleFont = new Font(Font, FontStyle.Bold);
                }

                TextRenderer.DrawText(e.Graphics, Text, titleFont, new Rectangle(8, 1, Width - 12, Font.Height + 6), ForeColor, flags);
            }

            protected override void OnFontChanged(EventArgs e)
            {
                base.OnFontChanged(e);

                if (titleFont != null)
                {
                    titleFont.Dispose();
                    titleFont = null;
                }
            }
        }

        // Track bars on the page ignore the mouse wheel: otherwise scrolling the page with the wheel
        // over a slider quietly changes that setting. The hook gives the wheel to the page, this is the
        // second line of defense in case a message reaches the bar itself.
        private class PageTrackBar : TrackBar
        {
            private const int WmMouseWheel = 0x020A;

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WmMouseWheel)
                {
                    return;
                }

                base.WndProc(ref m);
            }
        }

        // The mouse wheel is not passed to the page under it: the control under the cursor receives the
        // message itself, and only that control decides what to do. Application.AddMessageFilter is of no
        // use here: its filters are asked by the message loop of Windows Forms (Application.Run), while
        // this window lives inside the native editor, which pumps its messages itself - and so a filter is
        // never called at all. A hook of our own thread runs in the pump of the editor, before the message
        // reaches the control, and there the wheel can be taken away for the page.
        private class WheelHook
        {
            private const int WhGetMessage = 3;
            private const int WmMouseWheel = 0x020A;
            private const int WmNull = 0;
            private const int PmRemove = 1;
            private const uint GaRoot = 2;

            // The delegate lives in a field: the unmanaged code holds a pointer to it, so the garbage
            // collector must not move it away.
            private delegate IntPtr GetMsgProc(int code, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            private static extern IntPtr SetWindowsHookEx(int idHook, GetMsgProc lpfn, IntPtr hInstance, uint threadId);

            [DllImport("user32.dll")]
            private static extern bool UnhookWindowsHookEx(IntPtr hhk);

            [DllImport("user32.dll")]
            private static extern IntPtr CallNextHookEx(IntPtr hhk, int code, IntPtr wParam, IntPtr lParam);

            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
            private static extern IntPtr GetModuleHandle(string name);

            [DllImport("kernel32.dll", SetLastError = true)]
            private static extern uint GetCurrentThreadId();

            // Control.FromPoint is not in this .NET, so the window under the cursor is asked of Windows.
            [DllImport("user32.dll")]
            private static extern IntPtr WindowFromPoint(Point point);

            // Control.FromHandle walks every control of the application to find the window behind a
            // handle - far too slow for every notch of the wheel. The root window of the window under the
            // cursor says the same: the wheel is ours or it is not.
            [DllImport("user32.dll")]
            private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

            // The message Windows has just taken out of the queue: the first four fields are exactly where
            // Win32 puts them, and the editor is x86, the platform these fields are read on. The fields are
            // filled by the marshaller, not by us, hence the warning of the compiler is not of use here.
#pragma warning disable 649
            private struct Msg
            {
                public IntPtr hwnd;
                public uint message;
                public IntPtr wParam;
                public IntPtr lParam;
            }
#pragma warning restore 649

            private readonly SettingsMain page;
            private readonly GetMsgProc procedure;
            private IntPtr hook;

            public WheelHook(SettingsMain page)
            {
                this.page = page;
                procedure = new GetMsgProc(Run);
            }

            public void Install()
            {
                if (hook != IntPtr.Zero)
                {
                    return;
                }

                // A hook of our own thread: it is called by the pump of that very thread, the editor's
                // one, and it needs no native dll of its own.
                hook = SetWindowsHookEx(WhGetMessage, procedure, GetModuleHandle(null), GetCurrentThreadId());
            }

            public void Uninstall()
            {
                if (hook == IntPtr.Zero)
                {
                    return;
                }

                UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
            }

            private IntPtr Run(int code, IntPtr wParam, IntPtr lParam)
            {
                // A negative code means "pass the message to the next hook as it is".
                if (code >= 0 && (int)wParam == PmRemove && !page.IsDisposed)
                {
                    Msg msg = (Msg)Marshal.PtrToStructure(lParam, typeof(Msg));

                    if (msg.message == WmMouseWheel)
                    {
                        int notch = unchecked((short)((long)msg.wParam >> 16));

                        if (Take(notch))
                        {
                            // The wheel is ours: the message is emptied, so that no control sees it and a
                            // slider under the cursor does not change its setting behind the user's back.
                            Marshal.WriteInt32(lParam, Marshal.OffsetOf(typeof(Msg), "message").ToInt32(), WmNull);
                        }
                    }
                }

                return CallNextHookEx(hook, code, wParam, lParam);
            }

            // true when the wheel belongs to the page: the cursor stands over it.
            private bool Take(int notch)
            {
                if (!page.Visible)
                {
                    return false;
                }

                Point where = Cursor.Position;
                IntPtr under = WindowFromPoint(where);
                IntPtr root = under == IntPtr.Zero ? IntPtr.Zero : GetAncestor(under, GaRoot);

                if (under == IntPtr.Zero || root != page.Handle)
                {
                    return false;
                }

                // The bar scrolls the page like any ordinary bar: its own wheel is left to it.
                if (page.pageScrollBar != null && under == page.pageScrollBar.Handle)
                {
                    return false;
                }

                Rectangle area = page.panelContent.RectangleToScreen(page.panelContent.ClientRectangle);

                if (!area.Contains(where))
                {
                    return false;
                }

                page.OnMouseWheelOverPage(notch);
                return true;
            }
        }
    }
}
