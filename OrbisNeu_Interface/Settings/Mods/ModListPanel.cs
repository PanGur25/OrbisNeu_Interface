using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // Archives of mods on the page of the settings: a list with check marks and the buttons to add and to remove.
    // Every change is written at once. It works when a world is opened, or at once with the button "refresh the world".
    public class ModListPanel : TableLayoutPanel
    {
        private const int ListLines = 6;
        private const string ModFolder = "Data\\ModVDF";
        private const string OwnArchive = "OrbisNeu.mod";

        private readonly CheckedListBox listBox = new CheckedListBox();
        private readonly Button buttonAdd = NewButton();
        private readonly Button buttonRemove = NewButton();
        private readonly Button buttonReload = NewButton();
        private readonly Label labelHint = NewLabel();
        private readonly Label labelConflict = NewLabel();

        private List<ModItem> mods = new List<ModItem>();
        private bool filling;

        public ModListPanel()
        {
            Dock = DockStyle.Fill;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Margin = new Padding(0, 3, 0, 3);
            ColumnCount = 1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            listBox.Dock = DockStyle.Top;
            listBox.IntegralHeight = false;
            listBox.CheckOnClick = true;
            listBox.HorizontalScrollbar = true;
            listBox.Margin = new Padding(0, 4, 0, 6);
            listBox.ItemCheck += new ItemCheckEventHandler(OnItemCheck);
            listBox.SelectedIndexChanged += delegate { UpdateButtons(); };
            listBox.KeyDown += new KeyEventHandler(OnListKeyDown);
            SetListHeight();

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            buttons.WrapContents = false;
            buttons.Margin = new Padding(0);
            buttons.Controls.Add(buttonAdd);
            buttons.Controls.Add(buttonRemove);
            buttons.Controls.Add(buttonReload);

            buttonAdd.Click += delegate { AddFromDialog(); };
            buttonRemove.Click += delegate { RemoveSelected(); };
            buttonReload.Click += delegate { MainForm.ReloadWorld(); };

            Controls.Add(listBox, 0, 0);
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
            ShowMods(-1);
        }

        public void UpdateLang()
        {
            buttonAdd.Text = Localizator.Get("MODS_ADD");
            buttonRemove.Text = Localizator.Get("MODS_REMOVE");
            buttonReload.Text = Localizator.Get("MODS_RELOAD");
            labelHint.Text = Localizator.Get("MODS_RESTART");
            ShowMods(listBox.SelectedIndex);
        }

        // Colours which ThemeApplier does not know about.
        public void ApplyThemeColors()
        {
            BackColor = Theme.BgPanel;
            labelHint.ForeColor = Theme.FgMuted;
            labelConflict.ForeColor = Theme.IsDark ? Color.FromArgb(0xFF, 0x80, 0x80) : Color.FromArgb(0xC0, 0x20, 0x20);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            SetListHeight();
        }

        private void SetListHeight()
        {
            if (listBox != null)
            {
                listBox.Height = listBox.ItemHeight * ListLines + 6;
            }
        }

        private static Button NewButton()
        {
            Button button = new Button();
            button.AutoSize = true;
            button.MinimumSize = new Size(110, 28);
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

        private void ShowMods(int selected)
        {
            filling = true;
            listBox.BeginUpdate();
            listBox.Items.Clear();

            foreach (ModItem mod in mods)
            {
                bool found = File.Exists(Path.Combine(GameFolder, mod.Path));

                listBox.Items.Add(found ? mod.Name : mod.Name + "  (" + Localizator.Get("MODS_NO_FILE") + ")", mod.Enabled);
            }

            listBox.SelectedIndex = Math.Min(selected, mods.Count - 1);
            listBox.EndUpdate();
            filling = false;

            UpdateButtons();
            UpdateConflict();
        }

        private void UpdateButtons()
        {
            buttonRemove.Enabled = listBox.SelectedIndex >= 0;
        }

        // The line keeps its place when it is empty: the page measures its height only once.
        private void UpdateConflict()
        {
            labelConflict.Text = ModList.CountEnabled(mods) > 1 ? Localizator.Get("MODS_CONFLICT") : " ";
        }

        private void Save()
        {
            Imports.Stack_PushString(ModList.Format(mods));
            Imports.Stack_PushString(ModList.Key);
            Imports.Extern_SetSettingStr();
            UpdateConflict();
        }

        private void OnItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (filling)
            {
                return;
            }

            mods[e.Index].Enabled = e.NewValue == CheckState.Checked;
            Save();
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
            {
                RemoveSelected();
                e.Handled = true;
            }
        }

        // Only the line of the list: the file stays where it is.
        private void RemoveSelected()
        {
            int index = listBox.SelectedIndex;

            if (index < 0)
            {
                return;
            }

            mods.RemoveAt(index);
            Save();
            ShowMods(index);
        }

        private static string GameFolder
        {
            get { return Path.GetDirectoryName(Application.StartupPath); } // the exe lies in "system"
        }

        private void AddFromDialog()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                string folder = Path.Combine(GameFolder, ModFolder);

                dialog.Filter = Localizator.Get("MODS_FILES") + " (*.mod;*.vdf)|*.mod;*.vdf";
                dialog.InitialDirectory = Directory.Exists(folder) ? folder : GameFolder;
                dialog.Multiselect = true;
                dialog.RestoreDirectory = true;

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK)
                {
                    return;
                }

                foreach (string file in dialog.FileNames)
                {
                    AddFile(file);
                }
            }

            Save();
            ShowMods(mods.Count - 1);
        }

        private void AddFile(string file)
        {
            if (string.Equals(Path.GetFileName(file), OwnArchive, StringComparison.OrdinalIgnoreCase))
            {
                return; // the editor itself, it works already
            }

            string path = ModList.FromGameFolder(GameFolder, file) ?? CopyIntoGame(file);

            if (path != null)
            {
                ModList.Add(mods, path, true);
            }
        }

        // The game opens archives only inside of its own folder.
        private string CopyIntoGame(string file)
        {
            string path = Path.Combine(ModFolder, Path.GetFileName(file));
            string target = Path.Combine(GameFolder, path);
            string question = string.Format(Localizator.Get(File.Exists(target) ? "MODS_REPLACE" : "MODS_COPY"), Path.GetFileName(file), ModFolder);

            if (MessageBox.Show(FindForm(), question, Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return null;
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
                return path;
            }
            catch (Exception e)
            {
                if (!(e is IOException) && !(e is UnauthorizedAccessException))
                {
                    throw;
                }

                // for example, a mod which is connected now is in use and can't be replaced
                MessageBox.Show(FindForm(), e.Message, Path.GetFileName(file), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }
    }
}
