using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SpacerUnion.Common
{
    public static class ThemeApplier
    {
        private static readonly HashSet<GroupBox> _gbHandlers = new HashSet<GroupBox>();
        private static readonly Dictionary<Control, DarkWindow> _darkWindows = new Dictionary<Control, DarkWindow>();
        private static readonly Dictionary<Control, DarkFrame> _darkFrames = new Dictionary<Control, DarkFrame>();
        private static readonly HashSet<Control> _nativeHooks = new HashSet<Control>();
        private static readonly HashSet<Control> _spinnerHooks = new HashSet<Control>();
        private static readonly Dictionary<Control, Color> _ownColors = new Dictionary<Control, Color>();
        private static readonly HashSet<Form> _shownHooks = new HashSet<Form>();
        private static readonly HashSet<Button> _btnPaintHooks = new HashSet<Button>();
        private static readonly HashSet<CheckBox> _chkPaintHooks = new HashSet<CheckBox>();
        private static readonly HashSet<RadioButton> _radioPaintHooks = new HashSet<RadioButton>();
        private static readonly HashSet<ListView> _lvHandlers = new HashSet<ListView>();
        private static readonly HashSet<ComboBox> _cbHandlers = new HashSet<ComboBox>();
        private static readonly HashSet<ComboBox> _cbOwnerDrawApplied = new HashSet<ComboBox>();
        private static readonly HashSet<Label> _lblPaintHooks = new HashSet<Label>();
        private static readonly HashSet<ImageList> _ilDarkApplied = new HashSet<ImageList>();
        private static readonly List<Form> _registeredDialogs = new List<Form>();

        // Renderer instances are stateless with respect to an individual ToolStrip. Reusing them
        // avoids allocating a new renderer every time a form is reapplied after a theme change.
        private static readonly ToolStripRenderer _lightToolStripRenderer = new ToolStripProfessionalRenderer();
        private static readonly ToolStripRenderer _darkToolStripRenderer = new DarkToolStripRenderer();

        // The owner-draw paths can run once per visible cell or tab. Keep the palette resources
        // alive for the lifetime of the UI instead of allocating and disposing a GDI object for
        // every paint event.
        private static readonly SolidBrush _panelBrush = new SolidBrush(Color.Transparent);
        private static readonly SolidBrush _inputBrush = new SolidBrush(Color.Transparent);
        private static readonly SolidBrush _accentBrush = new SolidBrush(Color.Transparent);
        private static readonly SolidBrush _menuHighlightBrush = new SolidBrush(Color.Transparent);
        private static readonly SolidBrush _foregroundBrush = new SolidBrush(Color.Transparent);
        private static readonly Pen _borderPen = new Pen(Color.Transparent);
        private static bool _paintResourcesDark = !Theme.IsDark;

        private static void EnsurePaintResources()
        {
            bool isDark = Theme.IsDark;
            if (_paintResourcesDark == isDark) return;

            _panelBrush.Color = Theme.BgPanel;
            _inputBrush.Color = Theme.BgInput;
            _accentBrush.Color = Theme.Accent;
            _menuHighlightBrush.Color = Theme.MenuHigh;
            _foregroundBrush.Color = Theme.FgPrimary;
            _borderPen.Color = Theme.Border;
            _paintResourcesDark = isDark;
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_LEGACY = 19;

        private static void TryDarkenNative(Control c)
        {
            // A control on a tab which was not opened yet has no window: it gets the theme with the window
            if (_nativeHooks.Add(c)) c.HandleCreated += delegate { SetNativeTheme(c); };

            if (c.IsHandleCreated) SetNativeTheme(c);
        }

        private static void SetNativeTheme(Control c)
        {
            var combo = c as ComboBox;

            try
            {
                SetWindowTheme(c.Handle, !Theme.IsDark ? null : combo != null ? "DarkMode_CFD" : "DarkMode_Explorer", null);

                if (combo != null) SetWindowTheme(DarkComboBox.GetList(combo), Theme.IsDark ? "DarkMode_Explorer" : null, null);
                if (c is ListView) SetWindowTheme(SendMessage(c.Handle, LvmGetHeader, IntPtr.Zero, IntPtr.Zero), Theme.IsDark ? "DarkMode_ItemsView" : null, null);
            }
            catch { }
        }

        // A field without a frame lies inside something which has one
        private static BorderStyle GetBorder(Control c, BorderStyle present)
        {
            if (present == BorderStyle.None) return present;
            if (!_darkFrames.ContainsKey(c)) _darkFrames.Add(c, new DarkFrame(c));

            return Theme.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
        }

        private const int LvmGetHeader = 0x101F;

        // A colour which means something, such as the red of a field that must be filled in
        private static Color GetTextColor(Control c)
        {
            Color own;

            if (!_ownColors.TryGetValue(c, out own))
            {
                own = c.ForeColor;
                _ownColors.Add(c, own);
            }

            return Theme.HasHue(own) ? Theme.Readable(own) : Theme.FgPrimary;
        }

        public static void Apply(Form form)
        {
            if (form == null) return;
            EnsurePaintResources();
            form.SuspendLayout();
            try
            {
                ApplyWithRedrawOff(form);
            }
            finally
            {
                form.ResumeLayout(false);
            }
            TryApplyTitleBar(form);
            HookShownReapply(form);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        private const int WmSetRedraw = 0x000B;

        // WM_SETREDRAW switches the child windows off together with the parent, and Invalidate(true) of
        // a Form does not always reach them - controls stay unpainted. RedrawWindow with RDW_ALLCHILDREN
        // paints the whole tree. RDW_UPDATENOW is what makes the controls paint themselves right away:
        // RDW_ERASENOW only erases their places, and anything that draws itself would stand empty.
        private const uint RedrawEverything = 0x0001 /* RDW_INVALIDATE */ | 0x0004 /* RDW_ERASE */
            | 0x0080 /* RDW_ALLCHILDREN */ | 0x0100 /* RDW_UPDATENOW */ | 0x0400 /* RDW_FRAME */;

        // The walk assigns a color to every control of the window, and every such assignment repaints
        // that control: on a window with a thousand controls this is the slowest part of showing it.
        // Redraw is turned off while the walk runs, and the whole window paints once after it.
        private static void ApplyWithRedrawOff(Form form)
        {
            if (!form.IsHandleCreated)
            {
                ApplyToControl(form);
                ApplyRecursive(form);
                form.Invalidate(true);
                return;
            }

            IntPtr handle = form.Handle;

            SendMessage(handle, WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
            try
            {
                ApplyToControl(form);
                ApplyRecursive(form);
            }
            finally
            {
                SendMessage(handle, WmSetRedraw, new IntPtr(1), IntPtr.Zero);
            }

            // The children were turned off with the window: only a redraw of the whole tree makes them
            // paint again.
            RedrawWindow(handle, IntPtr.Zero, IntPtr.Zero, RedrawEverything);
        }

        private static void TryApplyTitleBar(Form form)
        {
            if (form.IsHandleCreated && form.Visible)
            {
                SetTitleBarDark(form);
                return;
            }
            // Shown hook handles this too via HookShownReapply
        }

        private static void HookShownReapply(Form form)
        {
            if (_shownHooks.Contains(form)) return;
            _shownHooks.Add(form);
            form.Shown += (s, e) =>
            {
                try
                {
                    var f = (Form)s;
                    SetTitleBarDark(f);
                    // Re-apply controls — some forms reset BackColor or only realize handles in their own Show flow
                    f.SuspendLayout();
                    try
                    {
                        ApplyWithRedrawOff(f);
                    }
                    finally
                    {
                        f.ResumeLayout(false);
                    }
                }
                catch { }
            };
        }

        private static void SetTitleBarDark(Form form)
        {
            int dark = Theme.IsDark ? 1 : 0;
            try
            {
                if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_LEGACY, ref dark, sizeof(int));
            }
            catch
            {
                // Pre-Win10-1809 or DWM disabled — caption stays light, no harm
            }
        }

        // Modal dialogs constructed by parent forms (e.g. ConfirmForm, VobCatalog Add/Edit) aren't in
        // OrbisNeu.windowsList, so the global ApplyAll pass skips them. Parents call RegisterDialog
        // once at construction time; ReapplyRegisteredDialogs runs on theme switch.
        public static void RegisterDialog(Form dialog)
        {
            if (dialog == null) return;
            if (!_registeredDialogs.Contains(dialog)) _registeredDialogs.Add(dialog);
            Apply(dialog);
        }

        public static void ReapplyRegisteredDialogs()
        {
            foreach (var d in _registeredDialogs)
            {
                if (d != null && !d.IsDisposed) Apply(d);
            }
        }

        public static void ApplyAll(IEnumerable<Form> forms)
        {
            if (forms == null) return;
            foreach (var f in forms)
            {
                if (f != null) Apply(f);
            }
        }

        private static void ApplyRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                ApplyToControl(c);
                if (c.HasChildren && !(c is UpDownBase)) ApplyRecursive(c); // the inner parts of a number field are its own
            }
        }

        private static void ApplyToControl(Control c)
        {
            if (c == null) return;

            if (c.ContextMenuStrip != null) ApplyToolStrip(c.ContextMenuStrip);

            if (c is TextBox)
            {
                var t = (TextBox)c;
                t.BackColor = Theme.BgInput;
                t.ForeColor = Theme.FgPrimary;
                t.BorderStyle = GetBorder(t, t.BorderStyle);
                TryDarkenNative(t);
                return;
            }

            if (c is RichTextBox)
            {
                var rt = (RichTextBox)c;
                rt.BackColor = Theme.BgInput;
                rt.ForeColor = Theme.FgPrimary;
                rt.BorderStyle = GetBorder(rt, rt.BorderStyle);
                TryDarkenNative(rt);
                return;
            }

            if (c is ListBox)
            {
                var lb = (ListBox)c;
                lb.BackColor = Theme.BgInput;
                lb.ForeColor = Theme.FgPrimary;
                lb.BorderStyle = GetBorder(lb, lb.BorderStyle);
                TryDarkenNative(lb);
                return;
            }

            if (c is TreeView)
            {
                ApplyTreeView((TreeView)c);
                return;
            }

            if (c is ListView)
            {
                ApplyListView((ListView)c);
                return;
            }

            if (c is ComboBox)
            {
                ApplyComboBox((ComboBox)c);
                return;
            }

            if (c is DataGridView)
            {
                ApplyDataGridView((DataGridView)c);
                return;
            }

            if (c is UpDownBase)
            {
                c.BackColor = Theme.BgInput;
                c.ForeColor = Theme.FgPrimary;
                ((UpDownBase)c).BorderStyle = Theme.IsDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;

                foreach (Control part in c.Controls)
                {
                    if (!(part is TextBox) && _spinnerHooks.Add(part)) part.Paint += DarkGlyphs.PaintSpinner;
                }

                c.Invalidate(true);
                return;
            }

            if (c is ScrollBar)
            {
                TryDarkenNative(c);
                return;
            }

            if (c is Button)
            {
                var b = (Button)c;
                // UseVisualStyleBackColor MUST be cleared before setting BackColor — otherwise
                // WinForms silently discards the BackColor in favor of the system visual style.
                b.UseVisualStyleBackColor = !Theme.IsDark;
                b.BackColor = Theme.BgPanel;
                b.ForeColor = GetTextColor(b);
                if (!Theme.IsDark) b.UseVisualStyleBackColor = true; // setting a colour has switched it off
                if (Theme.IsDark)
                {
                    b.FlatStyle = FlatStyle.Flat;
                    b.FlatAppearance.BorderColor = Theme.Border;
                    if (!_btnPaintHooks.Contains(b))
                    {
                        b.Paint += Button_PaintDisabledOverlay;
                        b.EnabledChanged += Button_EnabledChanged;
                        _btnPaintHooks.Add(b);
                    }
                }
                else
                {
                    b.FlatStyle = FlatStyle.Standard;
                }
                return;
            }

            if (c is CheckBox)
            {
                var cb = (CheckBox)c;
                cb.BackColor = Theme.BgPanel;
                cb.ForeColor = Theme.FgPrimary;
                if (Theme.IsDark && !_chkPaintHooks.Contains(cb))
                {
                    cb.Paint += CheckBox_PaintDisabledOverlay;
                    cb.Paint += DarkGlyphs.PaintCheckBox;
                    cb.EnabledChanged += CheckBox_EnabledChanged;
                    _chkPaintHooks.Add(cb);
                }
                return;
            }

            if (c is RadioButton)
            {
                var rb = (RadioButton)c;
                rb.BackColor = Theme.BgPanel;
                rb.ForeColor = Theme.FgPrimary;
                if (Theme.IsDark && !_radioPaintHooks.Contains(rb))
                {
                    rb.Paint += RadioButton_PaintDisabledOverlay;
                    rb.Paint += DarkGlyphs.PaintRadioButton;
                    rb.EnabledChanged += RadioButton_EnabledChanged;
                    _radioPaintHooks.Add(rb);
                }
                return;
            }

            if (c is MenuStrip || c is ToolStrip || c is StatusStrip)
            {
                ApplyToolStrip((ToolStrip)c);
                return;
            }

            if (c is GroupBox)
            {
                var gb = (GroupBox)c;
                gb.BackColor = Theme.BgPanel;
                gb.ForeColor = Theme.FgPrimary;
                if (!_gbHandlers.Contains(gb))
                {
                    gb.Paint += GroupBox_Paint;
                    _gbHandlers.Add(gb);
                }
                gb.Invalidate();
                return;
            }

            if (c is TabControl)
            {
                var tc = (TabControl)c;
                tc.BackColor = Theme.BgPanel;
                tc.ForeColor = Theme.FgPrimary;
                if (!_darkWindows.ContainsKey(tc)) _darkWindows.Add(tc, new DarkTabControl(tc));
                tc.Invalidate();
                return;
            }

            if (c is TabPage)
            {
                // TabPage defaults to UseVisualStyleBackColor=true, which silently discards BackColor
                // in favor of the system visual style. Disable it before setting BackColor so the
                // dark panel fill actually takes effect.
                var tp = (TabPage)c;
                tp.UseVisualStyleBackColor = !Theme.IsDark;
                tp.BackColor = Theme.BgPanel;
                tp.ForeColor = Theme.FgPrimary;
                if (!Theme.IsDark) tp.UseVisualStyleBackColor = true; // setting a colour has switched it off
                return;
            }

            if (c is Label)
            {
                var lbl = (Label)c;
                lbl.ForeColor = GetTextColor(lbl);

                // a background of its own, chosen for the other theme
                if (lbl.BackColor.A == 255 && Theme.IsDark == lbl.BackColor.GetBrightness() > 0.5f) lbl.BackColor = Theme.BgPanel;

                if (Theme.IsDark && !_lblPaintHooks.Contains(lbl))
                {
                    lbl.Paint += Label_PaintDisabledOverlay;
                    lbl.EnabledChanged += Label_EnabledChanged;
                    _lblPaintHooks.Add(lbl);
                }
                return;
            }

            // Forms, panels — generic
            c.BackColor = Theme.BgPanel;
            c.ForeColor = Theme.FgPrimary;

            if (c is TrackBar && !_darkWindows.ContainsKey(c)) _darkWindows.Add(c, new DarkTrackBar((TrackBar)c));
            if (c is ScrollableControl && !(c is Form)) TryDarkenNative(c); // its scroll bars

            var panel = c as Panel;

            if (panel != null && panel.BorderStyle != BorderStyle.None && !_darkFrames.ContainsKey(c)) _darkFrames.Add(c, new DarkFrame(c));
        }

        // Menus and bars. The windows of a context menu are not among the controls of the form
        private static void ApplyToolStrip(ToolStrip ts)
        {
            ts.BackColor = Theme.BgPanel;
            ts.ForeColor = Theme.FgPrimary;

            ToolStripRenderer renderer = Theme.IsDark ? _darkToolStripRenderer : _lightToolStripRenderer;

            if (!object.ReferenceEquals(ts.Renderer, renderer)) ts.Renderer = renderer;

            ApplyToFields(ts.Items);
        }

        private static void ApplyToFields(ToolStripItemCollection items)
        {
            foreach (ToolStripItem item in items)
            {
                if (item is ToolStripTextBox || item is ToolStripComboBox)
                {
                    item.BackColor = Theme.BgInput;
                    item.ForeColor = Theme.FgPrimary;
                }

                if (item is ToolStripButton) item.BackColor = Theme.BgPanel;

                var parent = item as ToolStripDropDownItem;

                if (parent != null) ApplyToFields(parent.DropDownItems);
            }
        }

        // ---- ComboBox (DropDownList variant ignores BackColor without OwnerDraw) ---

        private static void ApplyComboBox(ComboBox cb)
        {
            cb.BackColor = Theme.BgInput;
            cb.ForeColor = Theme.FgPrimary;
            cb.FlatStyle = Theme.IsDark ? FlatStyle.Flat : FlatStyle.Standard;
            if (Theme.IsDark)
            {
                if (cb.DrawMode == DrawMode.Normal)
                {
                    cb.DrawMode = DrawMode.OwnerDrawFixed;
                    _cbOwnerDrawApplied.Add(cb);
                }
                if (!_cbHandlers.Contains(cb))
                {
                    cb.DrawItem += ComboBox_DrawItem;
                    _cbHandlers.Add(cb);
                }
            }
            else if (_cbOwnerDrawApplied.Contains(cb))
            {
                // OwnerDraw is only needed for the dark palette. Returning to Normal lets the
                // native WinForms renderer handle light-mode combo boxes without a managed callback.
                cb.DrawMode = DrawMode.Normal;
                _cbOwnerDrawApplied.Remove(cb);
            }
            if (cb.DropDownStyle != ComboBoxStyle.Simple && !_darkWindows.ContainsKey(cb)) _darkWindows.Add(cb, new DarkComboBox(cb));

            TryDarkenNative(cb);
        }

        private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (!Theme.IsDark) { e.DrawBackground(); return; }
            EnsurePaintResources();
            var cb = (ComboBox)sender;
            // the closed list shows its text without the mark of a chosen line
            bool selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            e.Graphics.FillRectangle(selected ? _accentBrush : _inputBrush, e.Bounds);
            string text = (e.Index >= 0 && e.Index < cb.Items.Count)
                ? cb.GetItemText(cb.Items[e.Index])
                : string.Empty;
            var pad = new Rectangle(e.Bounds.X + 2, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 4), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, text, e.Font, pad, Theme.FgPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        // ---- DataGridView ----------------------------------------------------------

        private static void ApplyDataGridView(DataGridView dgv)
        {
            Color chosen = Theme.IsDark ? Theme.Accent : SystemColors.Highlight;
            Color chosenText = Theme.IsDark ? Theme.FgPrimary : SystemColors.HighlightText;

            dgv.BackgroundColor = Theme.IsDark ? Theme.BgInput : SystemColors.ButtonHighlight;
            dgv.GridColor = Theme.IsDark ? Theme.Border : SystemColors.ControlDark;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.EnableHeadersVisualStyles = !Theme.IsDark;

            SetCellColors(dgv.DefaultCellStyle, Theme.BgInput, Theme.FgPrimary, chosen, chosenText);

            foreach (var header in new[] { dgv.ColumnHeadersDefaultCellStyle, dgv.RowHeadersDefaultCellStyle })
            {
                SetCellColors(header, Theme.BgPanel, Theme.FgPrimary, Theme.IsDark ? Theme.BgPanel : chosen, chosenText);
            }
        }

        private static void SetCellColors(DataGridViewCellStyle style, Color back, Color text, Color chosen, Color chosenText)
        {
            style.BackColor = back;
            style.ForeColor = text;
            style.SelectionBackColor = chosen;
            style.SelectionForeColor = chosenText;
        }

        // ---- TreeView (selection-highlight readable in dark mode) ------------------

        private static void ApplyTreeView(TreeView tv)
        {
            tv.BackColor = Theme.BgInput;
            tv.ForeColor = Theme.FgPrimary;
            tv.BorderStyle = GetBorder(tv, tv.BorderStyle);
            ApplyImageListToDark(tv.ImageList);
            // OwnerDrawText repaints every visible node in managed code whenever the tree changes.
            // Large vob trees therefore stall on insert/remove/parent changes in dark mode.
            // Native rendering keeps the dark colors above while handling invalidation efficiently.
            tv.DrawMode = TreeViewDrawMode.Normal;
            TryDarkenNative(tv);
        }

        // ImageList icons (especially the property-tree's imgClass16x16.png / selWP.png / folder.png)
        // were embedded in the resx as 8bit/24bit bitmaps with a literal white backdrop. The designer
        // set TransparentColor=Transparent, which means "no transparency" for these formats. Result:
        // a white square framed each icon in dark mode.
        //
        // Critical: ImageList.TransparentColor only affects images added AFTER the setter is called.
        // Existing entries keep their original transparency. Workaround: snapshot images, clear the
        // list, set TransparentColor=White, then re-add — the white backdrop becomes transparent.
        // Idempotent via _ilDarkApplied.
        private static void ApplyImageListToDark(ImageList il)
        {
            if (il == null) return;
            if (Theme.IsDark && !_ilDarkApplied.Contains(il))
            {
                try
                {
                    int count = il.Images.Count;
                    if (count == 0)
                    {
                        il.TransparentColor = Color.White;
                        _ilDarkApplied.Add(il);
                        return;
                    }
                    var images = new Bitmap[count];
                    var keys = new string[count];
                    for (int i = 0; i < count; i++)
                    {
                        // Force RGB clone — keeps weiß-as-white so the transparency map matches at re-add time.
                        images[i] = new Bitmap(il.Images[i]);
                        keys[i] = il.Images.Keys[i];
                    }
                    il.Images.Clear();
                    il.TransparentColor = Color.White;
                    for (int i = 0; i < count; i++)
                    {
                        if (!string.IsNullOrEmpty(keys[i]))
                            il.Images.Add(keys[i], images[i]);
                        else
                            il.Images.Add(images[i]);
                    }
                    _ilDarkApplied.Add(il);
                }
                catch
                {
                    // If anything fails (e.g. another thread holding the list), leave it as-is rather
                    // than risk a half-rebuilt ImageList that breaks ImageIndex references.
                }
            }
            // Note: we never undo the dark-mode rebuild on theme-switch back to light — that would
            // require keeping pristine originals around. Acceptable: light-mode white-icons-on-white
            // are visually OK with TransparentColor=White (no white-frame artifact).
        }

        // ---- ListView (Details view: header + zebra/severity backgrounds) ----------

        private static void ApplyListView(ListView lv)
        {
            lv.BackColor = Theme.BgInput;
            lv.ForeColor = Theme.FgPrimary;
            lv.BorderStyle = GetBorder(lv, lv.BorderStyle);
            if (Theme.IsDark)
            {
                lv.OwnerDraw = true;
                if (!_lvHandlers.Contains(lv))
                {
                    lv.DrawColumnHeader += ListView_DrawColumnHeader;
                    lv.DrawItem += ListView_DrawItem;
                    lv.DrawSubItem += ListView_DrawSubItem;
                    _lvHandlers.Add(lv);
                }
            }
            else
            {
                // OwnerDraw is only needed for the dark palette. Returning to native drawing avoids
                // invoking three managed callbacks for every visible cell in light mode.
                if (_lvHandlers.Contains(lv))
                    lv.OwnerDraw = false;
            }
            TryDarkenNative(lv);
        }

        private static void ListView_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            if (!Theme.IsDark) { e.DrawDefault = true; return; }
            EnsurePaintResources();
            e.Graphics.FillRectangle(_panelBrush, e.Bounds);
            e.Graphics.DrawRectangle(_borderPen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            var textRect = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, textRect, Theme.FgPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }

        private static void ListView_DrawItem(object sender, DrawListViewItemEventArgs e)
        {
            if (!Theme.IsDark) { e.DrawDefault = true; return; }
            var lv = (ListView)sender;
            // In Details view, DrawSubItem renders each cell. Only handle non-Details here.
            if (lv.View == View.Details)
            {
                return;
            }
            bool selected = (e.State & ListViewItemStates.Selected) != 0;
            EnsurePaintResources();
            e.Graphics.FillRectangle(selected ? _accentBrush : _inputBrush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Item.Text, e.Item.Font, e.Bounds, Theme.FgPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        // Find a severity color in the item's subitems (e.g. INFO-blue / WARN-orange / CRIT-red
        // set as SubItem.BackColor in SearchErrorsForm). Returns Color.Empty if none.
        private static Color FindSeverityColor(ListViewItem item)
        {
            if (item == null) return Color.Empty;
            for (int i = 0; i < item.SubItems.Count; i++)
            {
                var sub = item.SubItems[i];
                var bg = sub.BackColor;
                if (bg.A == 0) continue;
                // Light-mode defaults (white / zebra-light grey) are not severity markers.
                bool isLight = bg == Color.White || (bg.R >= 220 && bg.G >= 220 && bg.B >= 220);
                if (isLight) continue;
                return bg;
            }
            return Color.Empty;
        }

        private static void ListView_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
        {
            if (!Theme.IsDark) { e.DrawDefault = true; return; }
            // Use the framework's authoritative Selected property — e.ItemState is unreliable on
            // ListViews with FullRowSelect=true + HideSelection=false; it can report Selected for
            // unselected rows, which made every row paint as if selected.
            bool selected = e.Item != null && e.Item.Selected;

            // All cells get the same uniform background — no per-column severity fill.
            EnsurePaintResources();
            e.Graphics.FillRectangle(selected ? _accentBrush : _inputBrush, e.Bounds);

            int textIndent = 4;
            if (e.ColumnIndex == 0)
            {
                // Severity stripe: drawn always on column 0, regardless of selection. For selected
                // rows we still want the severity visible (the accent bg is behind, stripe overlays).
                var severity = FindSeverityColor(e.Item);
                if (!severity.IsEmpty)
                {
                    using (var stripe = new SolidBrush(severity))
                        e.Graphics.FillRectangle(stripe, e.Bounds.X, e.Bounds.Y, 4, e.Bounds.Height);
                    textIndent = 8;
                }
            }

            // SubItem.ForeColor is often Color.Black (caller never sets it), unreadable on dark.
            var pad = new Rectangle(e.Bounds.X + textIndent, e.Bounds.Y,
                Math.Max(0, e.Bounds.Width - textIndent - 4), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.SubItem.Font ?? e.Item.Font, pad, Theme.FgPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // ---- Disabled-state overlays (Button / CheckBox / RadioButton) -------------

        private static void Button_EnabledChanged(object sender, EventArgs e) { ((Control)sender).Invalidate(); }
        private static void CheckBox_EnabledChanged(object sender, EventArgs e) { ((Control)sender).Invalidate(); }
        private static void RadioButton_EnabledChanged(object sender, EventArgs e) { ((Control)sender).Invalidate(); }
        private static void Label_EnabledChanged(object sender, EventArgs e) { ((Control)sender).Invalidate(); }

        private static TextFormatFlags AlignToFlags(ContentAlignment a)
        {
            TextFormatFlags f = TextFormatFlags.NoPadding;
            switch (a)
            {
                case ContentAlignment.TopLeft:      f |= TextFormatFlags.Top    | TextFormatFlags.Left; break;
                case ContentAlignment.TopCenter:    f |= TextFormatFlags.Top    | TextFormatFlags.HorizontalCenter; break;
                case ContentAlignment.TopRight:     f |= TextFormatFlags.Top    | TextFormatFlags.Right; break;
                case ContentAlignment.MiddleLeft:   f |= TextFormatFlags.VerticalCenter | TextFormatFlags.Left; break;
                case ContentAlignment.MiddleCenter: f |= TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter; break;
                case ContentAlignment.MiddleRight:  f |= TextFormatFlags.VerticalCenter | TextFormatFlags.Right; break;
                case ContentAlignment.BottomLeft:   f |= TextFormatFlags.Bottom | TextFormatFlags.Left; break;
                case ContentAlignment.BottomCenter: f |= TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter; break;
                case ContentAlignment.BottomRight:  f |= TextFormatFlags.Bottom | TextFormatFlags.Right; break;
            }
            return f;
        }

        private static void Label_PaintDisabledOverlay(object sender, PaintEventArgs e)
        {
            if (!Theme.IsDark) return;
            var lbl = (Label)sender;
            if (lbl.Enabled) return;

            Color bgColor = lbl.BackColor;
            if (bgColor == Color.Transparent || bgColor.A == 0)
                bgColor = lbl.Parent != null ? lbl.Parent.BackColor : Theme.BgPanel;

            using (var bg = new SolidBrush(bgColor))
                e.Graphics.FillRectangle(bg, lbl.ClientRectangle);

            TextRenderer.DrawText(e.Graphics, lbl.Text, lbl.Font, lbl.ClientRectangle,
                Theme.FgDisabled, AlignToFlags(lbl.TextAlign));
        }

        private static void Button_PaintDisabledOverlay(object sender, PaintEventArgs e)
        {
            if (!Theme.IsDark) return;
            var b = (Button)sender;
            if (b.Enabled) return;
            EnsurePaintResources();
            var g = e.Graphics;
            g.FillRectangle(_panelBrush, 0, 0, b.Width, b.Height);
            g.DrawRectangle(_borderPen, 0, 0, b.Width - 1, b.Height - 1);
            TextRenderer.DrawText(g, b.Text, b.Font, b.ClientRectangle, Theme.FgDisabled,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private static void CheckBox_PaintDisabledOverlay(object sender, PaintEventArgs e)
        {
            if (!Theme.IsDark) return;
            var cb = (CheckBox)sender;
            if (cb.Enabled) return;
            // Glyph occupies roughly the first 14-16px; overdraw only the text area to keep glyph intact.
            int glyphArea = 16;
            int textX = glyphArea;
            int textW = Math.Max(0, cb.Width - textX);
            var textRect = new Rectangle(textX, 0, textW, cb.Height);
            using (var bg = new SolidBrush(cb.BackColor))
                e.Graphics.FillRectangle(bg, textRect);
            TextRenderer.DrawText(e.Graphics, cb.Text, cb.Font, textRect, Theme.FgDisabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
        }

        private static void RadioButton_PaintDisabledOverlay(object sender, PaintEventArgs e)
        {
            if (!Theme.IsDark) return;
            var rb = (RadioButton)sender;
            if (rb.Enabled) return;
            int glyphArea = 16;
            int textX = glyphArea;
            int textW = Math.Max(0, rb.Width - textX);
            var textRect = new Rectangle(textX, 0, textW, rb.Height);
            using (var bg = new SolidBrush(rb.BackColor))
                e.Graphics.FillRectangle(bg, textRect);
            TextRenderer.DrawText(e.Graphics, rb.Text, rb.Font, textRect, Theme.FgDisabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
        }

        private static void GroupBox_Paint(object sender, PaintEventArgs e)
        {
            if (!Theme.IsDark) return;

            var gb = (GroupBox)sender;
            var g = e.Graphics;

            EnsurePaintResources();
            if (gb.BackColor == Theme.BgPanel)
                g.FillRectangle(_panelBrush, gb.ClientRectangle);
            else
                using (var bg = new SolidBrush(gb.BackColor))
                    g.FillRectangle(bg, gb.ClientRectangle);

            var textSize = string.IsNullOrEmpty(gb.Text)
                ? Size.Empty
                : g.MeasureString(gb.Text, gb.Font).ToSize();
            int top = textSize.Height / 2;

            var border = new Rectangle(0, top, gb.Width - 1, gb.Height - top - 1);
            g.DrawRectangle(_borderPen, border);

            if (!string.IsNullOrEmpty(gb.Text))
            {
                var textRect = new Rectangle(8, 0, textSize.Width, textSize.Height);
                if (gb.BackColor == Theme.BgPanel)
                    g.FillRectangle(_panelBrush, textRect);
                else
                    using (var bg = new SolidBrush(gb.BackColor))
                        g.FillRectangle(bg, textRect);
                Color titleColor = gb.Enabled ? gb.ForeColor : Theme.FgDisabled;
                if (gb.Enabled && gb.ForeColor == Theme.FgPrimary)
                    g.DrawString(gb.Text, gb.Font, _foregroundBrush, 8, 0);
                else
                    using (var fg = new SolidBrush(titleColor))
                        g.DrawString(gb.Text, gb.Font, fg, 8, 0);
            }
        }
    }
}
