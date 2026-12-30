using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // Archives of mods on the page of the settings: a tree with check marks and folders, the buttons are below it.
    // A folder which is off switches off everything in it, the marks inside stay as they were.
    // Every change is written at once. It works when a world is opened, or at once with the button "refresh the world".
    public class ModListPanel : TableLayoutPanel
    {
        private const int ListLines = 9;

        private readonly ModTreeView tree = new ModTreeView();
        private readonly Button buttonAdd = NewButton();
        private readonly Button buttonFolder = NewButton();
        private readonly Button buttonRemove = NewButton();
        private readonly Button buttonReload = NewButton();
        private readonly ToolStripMenuItem menuFolder = new ToolStripMenuItem();
        private readonly ToolStripMenuItem menuRename = new ToolStripMenuItem();
        private readonly ToolStripMenuItem menuRemove = new ToolStripMenuItem();
        private readonly Label labelHint = NewLabel();
        private readonly Label labelConflict = NewLabel();

        private List<ModNode> mods = new List<ModNode>();
        private bool filling;

        public ModListPanel()
        {
            Dock = DockStyle.Fill;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Margin = new Padding(0, 3, 0, 3);
            ColumnCount = 1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            tree.Dock = DockStyle.Top;
            tree.Margin = new Padding(0, 4, 0, 6);
            tree.ContextMenuStrip = BuildMenu();
            WireTree();
            SetListHeight();

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttons.WrapContents = false;
            buttons.Margin = new Padding(0);
            buttons.Controls.Add(buttonAdd);
            buttons.Controls.Add(buttonFolder);
            buttons.Controls.Add(buttonRemove);
            buttons.Controls.Add(buttonReload);

            buttonAdd.Click += delegate { AddFromDialog(); };
            buttonFolder.Click += delegate { AddFolder(); };
            buttonRemove.Click += delegate { RemoveSelected(); };
            buttonReload.Click += delegate { MainForm.ReloadWorld(); };

            Controls.Add(tree, 0, 0);
            Controls.Add(buttons, 0, 1);
            Controls.Add(labelHint, 0, 2);
            Controls.Add(labelConflict, 0, 3);

            UpdateButtons();
        }

        public void LoadMods()
        {
            Imports.Stack_PushString(ModList.Key);
            Imports.Extern_GetSettingStr();
            mods = ModList.Parse(Imports.Stack_PeekString());
            ShowMods(null);
        }

        public void UpdateLang()
        {
            buttonAdd.Text = Localizator.Get("MODS_ADD");
            buttonFolder.Text = menuFolder.Text = Localizator.Get("MODS_NEW_FOLDER");
            buttonRemove.Text = menuRemove.Text = Localizator.Get("MODS_REMOVE");
            buttonReload.Text = Localizator.Get("MODS_RELOAD");
            menuRename.Text = Localizator.Get("MODS_RENAME");
            labelHint.Text = Localizator.Get("MODS_RESTART");
            ShowMods(tree.SelectedMod);
        }

        // Colours which ThemeApplier does not know about.
        public void ApplyThemeColors()
        {
            BackColor = Theme.BgPanel;
            labelHint.ForeColor = Theme.FgMuted;
            labelConflict.ForeColor = Theme.IsDark ? Color.FromArgb(0xFF, 0x80, 0x80) : Color.FromArgb(0xC0, 0x20, 0x20);
            UpdateColors(tree.Nodes, true);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            SetListHeight();
        }

        private void SetListHeight()
        {
            if (tree != null)
            {
                tree.ItemHeight = Font.Height + 5;
                tree.Height = tree.ItemHeight * ListLines + 6;
            }
        }

        private static Button NewButton()
        {
            Button button = new Button();
            button.AutoSize = true;
            button.MinimumSize = new Size(100, 28);
            button.Margin = new Padding(0, 0, 8, 4);
            button.UseVisualStyleBackColor = true;
            return button;
        }

        private static Label NewLabel()
        {
            Label label = new Label();
            label.AutoSize = true;
            label.Margin = new Padding(0, 4, 0, 0);
            return label;
        }

        private ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            menuRename.ShortcutKeyDisplayString = "F2";
            menuRemove.ShortcutKeyDisplayString = "Del";
            menuFolder.Click += delegate { AddFolder(); };
            menuRename.Click += delegate { RenameSelected(); };
            menuRemove.Click += delegate { RemoveSelected(); };
            menu.Items.AddRange(new ToolStripItem[] { menuFolder, menuRename, menuRemove });
            menu.Opening += delegate { UpdateButtons(); };
            return menu;
        }

        private void WireTree()
        {
            tree.AfterCheck += new TreeViewEventHandler(OnAfterCheck);
            tree.AfterSelect += delegate { UpdateButtons(); };
            tree.AfterExpand += delegate(object sender, TreeViewEventArgs e) { SaveExpanded(e.Node, true); };
            tree.AfterCollapse += delegate(object sender, TreeViewEventArgs e) { SaveExpanded(e.Node, false); };
            tree.BeforeLabelEdit += delegate(object sender, NodeLabelEditEventArgs e) { e.CancelEdit = !((ModNode)e.Node.Tag).IsFolder; };
            tree.AfterLabelEdit += new NodeLabelEditEventHandler(OnAfterLabelEdit);
            tree.KeyDown += new KeyEventHandler(OnTreeKeyDown);
            tree.MoveRequested += new Action<ModNode, List<ModNode>, ModNode>(MoveMod);
        }

        //============================================ the tree ============================================

        private void ShowMods(ModNode selected)
        {
            filling = true;
            tree.BeginUpdate();
            tree.Nodes.Clear();
            tree.Mods = mods;
            Fill(tree.Nodes, mods);
            UpdateColors(tree.Nodes, true);
            tree.SelectedNode = selected == null ? null : FindLine(tree.Nodes, selected);
            tree.EndUpdate();
            filling = false;

            UpdateButtons();
            UpdateConflict();
        }

        private static void Fill(TreeNodeCollection lines, List<ModNode> list)
        {
            foreach (ModNode mod in list)
            {
                TreeNode line = lines.Add(mod.Name);
                line.Tag = mod;

                if (mod.IsFolder)
                {
                    Fill(line.Nodes, mod.Children);

                    if (mod.Expanded)
                    {
                        line.Expand();
                    }
                }
                else
                {
                    line.ToolTipText = mod.Path;

                    if (!ModFiles.Exists(mod.Path))
                    {
                        line.Text += "  (" + Localizator.Get("MODS_NO_FILE") + ")";
                    }
                }

                line.Checked = mod.Enabled;
            }
        }

        private static TreeNode FindLine(TreeNodeCollection lines, ModNode mod)
        {
            foreach (TreeNode line in lines)
            {
                TreeNode found = line.Tag == mod ? line : FindLine(line.Nodes, mod);

                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        // Everything in a folder which is off is grey
        private static void UpdateColors(TreeNodeCollection lines, bool parentsAreOn)
        {
            foreach (TreeNode line in lines)
            {
                line.ForeColor = parentsAreOn ? Theme.FgPrimary : Theme.FgMuted;
                UpdateColors(line.Nodes, parentsAreOn && ((ModNode)line.Tag).Enabled);
            }
        }

        private void UpdateButtons()
        {
            ModNode mod = tree.SelectedMod;

            buttonRemove.Enabled = menuRemove.Enabled = mod != null;
            menuRename.Enabled = mod != null && mod.IsFolder;
        }

        // The line keeps its place when it is empty: the page measures its height only once.
        private void UpdateConflict()
        {
            labelConflict.Text = ModList.CountEnabled(mods) > 1 ? Localizator.Get("MODS_CONFLICT") : " ";
        }

        //============================================= changes ============================================

        private void Save()
        {
            Imports.Stack_PushString(ModList.Format(mods));
            Imports.Stack_PushString(ModList.Key);
            Imports.Extern_SetSettingStr();
            UpdateConflict();
        }

        private void OnAfterCheck(object sender, TreeViewEventArgs e)
        {
            if (filling)
            {
                return;
            }

            ((ModNode)e.Node.Tag).Enabled = e.Node.Checked;
            UpdateColors(tree.Nodes, true);
            Save();
        }

        private void SaveExpanded(TreeNode line, bool expanded)
        {
            if (filling)
            {
                return;
            }

            ((ModNode)line.Tag).Expanded = expanded;
            Save();
        }

        private void OnTreeKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                RemoveSelected();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                RenameSelected();
                e.Handled = true;
            }
        }

        private void MoveMod(ModNode mod, List<ModNode> target, ModNode before)
        {
            if (ModList.Move(mods, mod, target, before))
            {
                Save();
                ShowMods(mod);
            }
        }

        // New lines come into the folder which is chosen, or next to the chosen archive.
        private List<ModNode> TargetList()
        {
            ModNode mod = tree.SelectedMod;

            if (mod == null)
            {
                return mods;
            }

            return mod.IsFolder ? mod.Children : ModList.FindOwner(mods, mod);
        }

        private void AddFolder()
        {
            ModNode folder = ModNode.NewFolder(Localizator.Get("MODS_NEW_FOLDER"));

            TargetList().Add(folder);
            OpenParents(folder);
            Save();
            ShowMods(folder);
            RenameSelected();
        }

        private void OpenParents(ModNode mod)
        {
            for (List<ModNode> list = mods; list != null; )
            {
                ModNode parent = list.Find(delegate(ModNode node) { return node != mod && node.Contains(mod); });

                if (parent != null)
                {
                    parent.Expanded = true;
                }

                list = parent == null ? null : parent.Children;
            }
        }

        private void RenameSelected()
        {
            if (tree.SelectedMod != null && tree.SelectedMod.IsFolder)
            {
                tree.Focus();
                tree.SelectedNode.BeginEdit();
            }
        }

        private void OnAfterLabelEdit(object sender, NodeLabelEditEventArgs e)
        {
            string title = ModList.CleanTitle(e.Label);

            e.CancelEdit = true; // the text is set here, without the characters which are not allowed

            if (title.Length != 0)
            {
                ((ModNode)e.Node.Tag).Title = title;
                e.Node.Text = title;
                Save();
            }
        }

        // Only the line of the list: the file stays where it is, and so do the archives of a folder.
        private void RemoveSelected()
        {
            ModNode mod = tree.SelectedMod;

            if (mod == null)
            {
                return;
            }

            TreeNode next = tree.SelectedNode.NextNode ?? tree.SelectedNode.PrevNode ?? tree.SelectedNode.Parent;

            ModList.Remove(mods, mod);
            Save();
            ShowMods(next == null ? null : (ModNode)next.Tag);
        }

        private void AddFromDialog()
        {
            List<ModNode> target = TargetList();
            ModNode last = null;

            foreach (string path in ModFiles.Choose(FindForm()))
            {
                if (!ModList.Has(mods, path))
                {
                    last = ModNode.NewArchive(path, true);
                    target.Add(last);
                }
            }

            if (last != null)
            {
                OpenParents(last);
                Save();
                ShowMods(last);
            }
        }
    }
}
