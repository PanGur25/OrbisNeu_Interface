
using SpacerUnion.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SpacerUnion
{
   

    public partial class ObjTree : Form
    {
        public static TreeNode previousSelectedNode = null;


        public static Dictionary<uint, TreeEntry> globalEntries = new Dictionary<uint, TreeEntry>();
        public static Dictionary<uint, TreeEntry> tempEntries = new Dictionary<uint, TreeEntry>();
        private static Dictionary<string, TreeNode> _folderCache = new Dictionary<string, TreeNode>();


        static bool nextAfterEventBlocked = false;
        static TreeNode lastSelectedNode = null;
        private TreeNode dragHoverNode;
        private Color dragHoverBackColor;
        private Color dragHoverForeColor;
        private uint contextMenuParentVob;
        private readonly ToolTip groupSelectionTip;

        public ObjTree()
        {
            InitializeComponent();
            ((GroupSelectionTreeView)globalTree).GroupClick =
                (point, modifiers, twice) => HandleGroupTreeClick(globalTree, point, modifiers, twice);
            ((GroupSelectionTreeView)quickTree).GroupClick =
                (point, modifiers, twice) => HandleGroupTreeClick(quickTree, point, modifiers, twice);
            groupSelectionTip = new ToolTip(components);
            UpdateGroupSelectionTip();
            Helper.EnableDoubleBuffering(globalTree);
            ApplyPolySelectionActiveStyle();
            Theme.ThemeChanged += ApplyPolySelectionActiveStyle;
            globalTree.AllowDrop = true;
            globalTree.ItemDrag += globalTree_ItemDrag;
            globalTree.DragEnter += globalTree_DragEnter;
            globalTree.DragOver += globalTree_DragOver;
            globalTree.DragDrop += globalTree_DragDrop;
            globalTree.DragLeave += globalTree_DragLeave;
            quickVobMan = new QuickVobsManager();

            //this.imageListObjects.ImageSize = new Size(16, 16);
        }

        private void ApplyPolySelectionActiveStyle()
        {
            labelPolySelectionActive.BackColor = Theme.BgPanel;
            labelPolySelectionActive.ForeColor = Theme.Error;
            globalTree.Invalidate();
            quickTree.Invalidate();
        }

        private void UpdateGroupSelectionTip()
        {
            groupSelectionTip.SetToolTip(globalTree, Localizator.Get("MULTI_LIST_HELP"));
            groupSelectionTip.SetToolTip(quickTree, Localizator.Get("MULTI_LIST_HELP"));
        }

        /// <summary>Consume a group click before native tree selection; false preserves normal navigation.</summary>
        internal bool HandleGroupTreeClick(TreeView tree, Point point, Keys modifiers, bool twice)
        {
            if (OrbisNeu.form == null || !OrbisNeu.form.IsMultiSelectionMode
                || string.IsNullOrEmpty(OrbisNeu.form.currentWorldName)) return false;
            var hit = tree.HitTest(point);
            // Expanders and folders keep their normal tree navigation behavior.
            uint vob;
            if ((hit.Location & (TreeViewHitTestLocations.Label | TreeViewHitTestLocations.Image)) == 0
                || !TryGetVobNode(hit.Node, out vob)) return false;
            if (Imports.Extern_IsGameModActive() != 0) return true;
            int action = (modifiers & Keys.Alt) != 0 ? 2
                : (modifiers & (Keys.Control | Keys.Shift)) != 0 ? 1 : 0;
            int count = Imports.Extern_ChangeMultiSelection(vob, action);
            if (count >= 0)
            {
                tree.SelectedNode = hit.Node;
                if (twice && action == 0) Imports.Extern_SelectVob(vob);
            }
            OrbisNeu.form.RefreshMultiSelectionWindow();
            return true;
        }

        /// <summary>Share one backend address snapshot between Objects and Fast access highlighting.</summary>
        internal void RefreshMultiSelection(bool active)
        {
            if (IsDisposed) return;
            var selected = new HashSet<uint>();
            if (active)
            {
                int count = Imports.Extern_GetMultiSelectionVobs(null, 0);
                if (count > 0)
                {
                    var addresses = new uint[count];
                    count = Imports.Extern_GetMultiSelectionVobs(addresses, addresses.Length);
                    selected.UnionWith(addresses.Take(Math.Max(0, Math.Min(count, addresses.Length))));
                }
            }
            ((GroupSelectionTreeView)globalTree).SetGroupSelection(active, selected);
            ((GroupSelectionTreeView)quickTree).SetGroupSelection(active, selected);
        }

        public void UpdateLang()
        {
            UpdateGroupSelectionTip();
            this.Text = Localizator.Get("WIN_TREE_TITLE");
            buttonCollapse.Text = Localizator.Get("buttonCollapse");
            buttonExpand.Text = Localizator.Get("buttonExpand");
            buttonTreeSort.Text = Localizator.Get("buttonTreeSort");

            toolStripMenuItem2.Text = Localizator.Get("CONTEXTMENU_TREE_INSERT_VOBTREE_PARENT");
            insertVobTreeGlobalToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_TREE_INSERT_VOBTREE_GLOBAL");
            toolStripMenuItem1.Text = Localizator.Get("CONTEXTMENU_TREE_SAVE_VOBTREE");
            removeVobToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_TREE_REMOVE_VOB");
            //---------------------------------
            makeParentOfSelectedVobsToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_TREE_PARENT_SELECTED");
            makeGlobalParentToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_TREE_ADD_PARENT");
            clearGlobalParentToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_TREE_REMOVE_PARENT");
            AddQuickVobToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_TREE_ADD_VOB");
            //---------------------------------
            toolStripMenuRestorePos.Text = Localizator.Get("CONTEXTMENU_TREE_RESTORE_POS");
            tempInvisibleToolStrip.Text = Localizator.Get("CONTEXTMENU_TREE_REPLACE_FROM_PARENT");


            SaveVisualTofileCommon.Text = Localizator.Get("CONTEXTMENU_SAVE_VISUAL_TO_FILE");
            allChildrenVobsToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_SAVE_VISUAL_TO_FILE_CHILDREN");
            onlyParentVobToolStripMenuItem.Text = Localizator.Get("CONTEXTMENU_SAVE_VISUAL_TO_FILE_ONLY_PARENT");



            tabControlObjectList.TabPages[0].Text = Localizator.Get("TAB_PAGE_OBJECTS");
            tabControlObjectList.TabPages[1].Text = Localizator.Get("QUICKVOBS_ACCESS");
            // tabControlObjectList.TabPages[2].Text = Localizator.Get("TAB_PAGE_MATERIALS");

            contextMenuQuick.Items[0].Text = Localizator.Get("CONTEXTMENU_TREE_REMOVE_PARENT");
            contextMenuQuick.Items[1].Text = Localizator.Get("CONTEXTMENU_FAST_REMOVE_VOB");
            contextMenuQuick.Items[2].Text = Localizator.Get("CONTEXTMENU_TREE_CREATE_CAMERA_START_POS");
            /*
            buttonCollapseMatTree.Text = Localizator.Get("buttonCollapse");
            buttonExpandMatTree.Text = Localizator.Get("buttonExpand");
            buttonSortMatTree.Text = Localizator.Get("buttonTreeSort");
            */
        }


        public static int noParentCount = 0;

        static int countNodeView = 0;

        // Batch mode: the engine wraps mass deletions in toggleUIElement(FALSE/TRUE). While the
        // batch is open, OnVobRemove only accumulates addresses; the tree/dictionary/lists are
        // updated once in EndVobRemovalBatch. Mass removal was O(all vobs * per-vob tree refresh).
        static int vobRemovalBatchDepth = 0;
        // set by the engine (OnConvertMode) while the search-and-convert loop runs:
        // AddInfoUserAction uses it to suppress per-vob log spam during conversion
        public static bool convertInProgress = false;
        static bool debugSelect = false; // debug output to console


      

        private void buttonCollapse_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            Helper.BeginUpdateFast(globalTree);

            globalTree.CollapseAll();

            Helper.EndUpdateFast(globalTree);

        }

        private void buttonExpand_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            Helper.BeginUpdateFast(globalTree);

            globalTree.ExpandAll();

            Helper.EndUpdateFast(globalTree);


           
        }

        private void ObjTree_FormClosing(object sender, FormClosingEventArgs e)
        {
            this.Hide();
            e.Cancel = true;
            OrbisNeu.form.SetIconActive("objlist", false);
        }


        


        private void globalTree_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_VOBCATALOG_POLYSELECT_TURNOFF"));
                Imports.Extern_PrintRed();
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

           


            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            

            uint addr = Convert.ToUInt32(node.Tag);

            ConsoleEx.WriteLineGreen("OnSelectDoubleClick node: vob " + Utils.ToHex(addr));

            Imports.Extern_SelectVob(addr);
            OrbisNeu.form.Focus();
        }

        private void globalTree_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                return;
            }

            // During a removal batch the engine already freed the removed vobs: selecting a
            // neighboring (not yet removed) node would call Extern_SelectVobSync on a dangling
            // address -> AV in Gothic2.exe. Skip native selection until the batch is done.
            if (vobRemovalBatchDepth > 0 || pendingVobRemoves.Count > 0)
            {
                if (debugSelect) ConsoleEx.WriteLineGreen("[REMOVE] AfterSelect skipped: removal batch active");
                return;
            }

            TreeView tree = sender as TreeView;

            if (nextAfterEventBlocked)
            {
                ConsoleEx.WriteLineGreen("AfterSelect event was aborted.");
                nextAfterEventBlocked = false;

                if (lastSelectedNode != null)
                {
                    tree.SelectedNode = lastSelectedNode;
                }

                return;
            }
           
            TreeNode node = globalTree.SelectedNode;

            if (node == null || node.Tag == null) return;
            if (previousSelectedNode != null)
            {
                if (previousSelectedNode.Tag.ToString() == Constants.TAG_FOLDER)
                {
                    previousSelectedNode.SelectedImageIndex = 0;
                }
                else
                {
                    previousSelectedNode.SelectedImageIndex = 1;
                }
                
            }

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            node.SelectedImageIndex = 4;



           

            uint addr = Convert.ToUInt32(node.Tag);

           // ConsoleEx.WriteLineGreen("AfterSelect node: vob " + Utils.ToHex(addr));

            if (node.Text.Contains("zCVobWaypoint") || node.Text.Contains("zCVobSpot"))
            {
               // ObjectsWin.ChangeTab(4);
            }

            if (!OrbisNeu.form.IsMultiSelectionMode)
            {
                Imports.Extern_SelectVobSync(addr);
                OrbisNeu.form.Focus();
            }
        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (OrbisNeu.objTreeWin.globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }


            saveFileDialogVobTree.Filter = Constants.FILE_FILTER_OPEN_VOBTREE;



            Imports.Stack_PushString("treeVobPath");
            Imports.Extern_GetSettingStr();
            string path = Imports.Stack_PeekString();

            string fileName = OrbisNeu.objTreeWin.globalTree.SelectedNode.Text;

            //MessageBox.Show(path);


            saveFileDialogVobTree.InitialDirectory = Utils.GetInitialDirectory(path);


            saveFileDialogVobTree.RestoreDirectory = true;
            saveFileDialogVobTree.FileName = fileName + ".ZEN";

            //Imports.Extern_BlockMouse(true);

            if (saveFileDialogVobTree.ShowDialog(this) == DialogResult.OK)
            {



                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(saveFileDialogVobTree.FileName))));
                Imports.Stack_PushString("treeVobPath");
                Imports.Extern_SetSettingStr();


                string filePath = saveFileDialogVobTree.FileName;
                Imports.Stack_PushString(filePath);
                Imports.Extern_SaveVobTree();

               

                if (File.Exists(filePath))
                {
                    Imports.Stack_PushString(Localizator.Get("UNION_VOBTREE_SAVE"));
                    Imports.Extern_PrintGreen();

                    string fileNameForInfo = Path.GetFileName(filePath);

                    OrbisNeu.form.AddText("[->] " + Localizator.Get("UNION_VOBTREE_SAVE") + " | " + fileNameForInfo, Color.Green);

                }
                else
                {
                    Imports.Stack_PushString(Localizator.Get("UNION_VOBTREE_SAVE_ERROR"));
                    Imports.Extern_PrintRed();

                    
                    string fileNameForInfo = Path.GetFileName(filePath);

                    OrbisNeu.form.AddText("[->] " + Localizator.Get("UNION_VOBTREE_SAVE_ERROR") + " | " + fileNameForInfo, Color.FromArgb(255, 255, 0, 0));
                }
                    
            }
            
        }

        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
            if (globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }


            openFileDialogVobTree.Filter = Constants.FILE_FILTER_OPEN_VOBTREE;
    


            Imports.Stack_PushString("treeVobPath");
            Imports.Extern_GetSettingStr();
            string path = Imports.Stack_PeekString();

            string fileName = OrbisNeu.objTreeWin.globalTree.SelectedNode.Text;

            //MessageBox.Show(path);

            openFileDialogVobTree.InitialDirectory = Utils.GetInitialDirectory(path);

            openFileDialogVobTree.RestoreDirectory = true;

            //Imports.Extern_BlockMouse(true);

            if (openFileDialogVobTree.ShowDialog(this) == DialogResult.OK)
            {
                bool insertNearCamera = false;

                DialogResult dialogResult = MessageBox.Show(Localizator.Get("WIN_MSG_CONFIRM_PLACENEARCAM"), Localizator.Get("WIN_MSG_CONFIRM_INSERTVOBTREE"), MessageBoxButtons.YesNo);
                if (dialogResult == DialogResult.Yes)
                {
                    insertNearCamera = true;
                }
                else if (dialogResult == DialogResult.No)
                {
                    insertNearCamera = false;
                }

                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(openFileDialogVobTree.FileName))));
                Imports.Stack_PushString("treeVobPath");
                Imports.Extern_SetSettingStr();


                string filePath = openFileDialogVobTree.FileName;
                Imports.Stack_PushString(filePath);
                Imports.Extern_OpenVobTree(false, insertNearCamera);

                string fileNameForInfo = Path.GetFileName(filePath);

                OrbisNeu.form.AddText("[+] " + Localizator.Get("UNION_VOBTREE_INSERT") + " | " + fileNameForInfo, 
                    Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.FromArgb(255, 255, 0, 0));

            }

            
        }

        private void insertVobTreeGlobalToolStripMenuItem_Click(object sender, EventArgs e)
        {


            openFileDialogVobTree.Filter = Constants.FILE_FILTER_OPEN_VOBTREE;



            Imports.Stack_PushString("treeVobPath");
            Imports.Extern_GetSettingStr();
            string path = Imports.Stack_PeekString();

            string fileName = OrbisNeu.objTreeWin.globalTree.SelectedNode.Text;

            //MessageBox.Show(path);

            openFileDialogVobTree.InitialDirectory = Utils.GetInitialDirectory(path);

            openFileDialogVobTree.RestoreDirectory = true;

            //Imports.Extern_BlockMouse(true);

            if (openFileDialogVobTree.ShowDialog(this) == DialogResult.OK)
            {
                bool insertNearCamera = false;

                DialogResult dialogResult = MessageBox.Show(Localizator.Get("WIN_MSG_CONFIRM_PLACENEARCAM"), Localizator.Get("WIN_MSG_CONFIRM_INSERTVOBTREE"), MessageBoxButtons.YesNo);
                if (dialogResult == DialogResult.Yes)
                {
                    insertNearCamera = true;
                }
                else if (dialogResult == DialogResult.No)
                {
                    insertNearCamera = false;
                }

                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(openFileDialogVobTree.FileName))));
                Imports.Stack_PushString("treeVobPath");
                Imports.Extern_SetSettingStr();


                string filePath = openFileDialogVobTree.FileName;
                Imports.Stack_PushString(filePath);
                Imports.Extern_OpenVobTree(true, insertNearCamera);

                if (OrbisNeu.objTreeWin.globalTree.SelectedNode != null)
                {
                    OrbisNeu.objTreeWin.globalTree.SelectedNode.Expand();
                }

                string fileNameForInfo = Path.GetFileName(filePath);

                OrbisNeu.form.AddText("[+] " + Localizator.Get("UNION_VOBTREE_INSERT") + " | " + fileNameForInfo, 
                    Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.FromArgb(255, 255, 0, 0));
            }
            
        }

        private void removeVobToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            OrbisNeu.form.ToggleWindowOnTop(true);

            DialogResult dialogResult = MessageBox.Show(Localizator.Get("WIN_MSG_CONFIRM_REMOVEVOB"), Localizator.Get("WIN_MSG_CONFIRM"), MessageBoxButtons.YesNo);
            if (dialogResult == DialogResult.Yes)
            {
                
                uint vob = 0;

                uint.TryParse(tag, out vob);

                Imports.Extern_RemoveVob(vob);
            }

            OrbisNeu.form.ToggleWindowOnTop(false);


        }

        private void globalTree_NodeMouseClick_1(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_VOBCATALOG_POLYSELECT_TURNOFF"));
                Imports.Extern_PrintRed();
                return;
            }

            globalTree.SelectedNode = e.Node;
        }

        private void buttonTreeSort_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            var sw = Stopwatch.StartNew();

            //globalTree.Sort();
            Helper.SortWholeTree(globalTree);
            sw.Stop();

            //MessageBox.Show($"Sort() done in {sw.ElapsedMilliseconds} ms");
        }

        private void globalTree_BeforeSelect(object sender, TreeViewCancelEventArgs e)
        {
            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_VOBCATALOG_POLYSELECT_TURNOFF"));
                Imports.Extern_PrintRed();
                e.Cancel = true;
                return;
            }

            previousSelectedNode = globalTree.SelectedNode;
        }

        private void ObjTree_Load(object sender, EventArgs e)
        {
            if (Properties.Settings.Default.TreeWinLocation != null)
            {
                this.Location = Properties.Settings.Default.TreeWinLocation;
            }

            

        }

        private void ObjTree_Shown(object sender, EventArgs e)
        {
        }

        private void ObjTree_KeyPress(object sender, KeyPressEventArgs e)
        {
           // e.Handled = true;
        }

        private void globalTree_KeyPress(object sender, KeyPressEventArgs e)
        {
            e.Handled = true;
        }

        private void globalTree_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Apps || (e.Shift && e.KeyCode == Keys.F10))
            {
                TryGetVobNode(globalTree.SelectedNode, out contextMenuParentVob);
            }
        }

        private void makeGlobalParentToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }


            uint vob = 0;


            uint.TryParse(tag, out vob);



            int canBeParent = Imports.Extern_CanBeGlobalParent(vob);


            if (canBeParent == 0)
            {
                MessageBox.Show(Localizator.Get("QUICKVOBS_CANTBE_PARENT"));
                return;
            }



            var globalEntry = quickVobMan.GetGlobalParentNode();


            if (globalEntry != null )
            {
                if (globalEntry.quickNode != null)
                {
                    quickTree.Nodes.Remove(globalEntry.quickNode);
                }

                globalEntry.Clean();
            }
            else
            {
                globalEntry = quickVobMan.Add();
                globalEntry.isParent = true;
            }

            

            TreeNodeCollection nodes = OrbisNeu.objTreeWin.quickTree.Nodes;

            int classNameFoundPos = -1;

            classNameFoundPos = CreateAndGetFolderQuickTree(Localizator.Get("QUICKVOBS_PARENT"));

            TreeNode newNode = nodes[classNameFoundPos].Nodes.Add(node.Name);
            newNode.Tag = node.Tag;
            newNode.ImageIndex = 1;
            newNode.SelectedImageIndex = 1;
            newNode.Text = node.Text;

            globalEntry.quickNode = newNode;
            globalEntry.realNode = node;

            Utils.PrintLogInfo("[~]: ", Localizator.Get("WIN_INFO_SHOW_ACTION_SET_GLOBAL_PARENT"), Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkViolet);


            Imports.Extern_MakeGlobalParent(vob);
        }

        private void clearGlobalParentToolStripMenuItem_Click(object sender, EventArgs e)
        {

            var globalEntry = quickVobMan.GetGlobalParentNode();

            if (globalEntry != null && globalEntry.quickNode != null)
            {
                quickTree.Nodes.Remove(globalEntry.quickNode);
                globalEntry.Clean();

                Utils.AddInfoUserAction("[~]: " + Localizator.Get("WIN_INFO_SHOW_ACTION_NULL_GLOBAL_PARENT")
               + ".", Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkViolet);
            }

            Imports.Extern_CleanGlobalParent();
        }

        private void makeParentOfSelectedVobsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (contextMenuParentVob == 0) return;

            int moved = Imports.Extern_ReparentSelectedVobs(contextMenuParentVob);
            if (moved == 0) return;

            TreeEntry parentEntry;
            if (globalEntries.TryGetValue(contextMenuParentVob, out parentEntry) && parentEntry.node != null)
            {
                parentEntry.node.Expand();
                parentEntry.node.EnsureVisible();
            }

            Utils.AddInfoUserAction("[~]: " + Localizator.Get("CONTEXTMENU_TREE_PARENT_SELECTED")
                + " (" + moved + ").", Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkViolet);
        }

        private void contextMenuStripTree_Opening(object sender, CancelEventArgs e)
        {
            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_VOBCATALOG_POLYSELECT_TURNOFF"));
                Imports.Extern_PrintRed();
                e.Cancel = true;
                return;
            }

            bool multiSelection = OrbisNeu.form.IsMultiSelectionMode;
            makeParentOfSelectedVobsToolStripMenuItem.Visible = multiSelection;
            makeParentOfSelectedVobsToolStripMenuItem.Enabled = multiSelection
                && contextMenuParentVob != 0
                && globalEntries.ContainsKey(contextMenuParentVob)
                && Imports.Extern_GetMultiSelectionCount() > 0;
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabControlObjectList.SelectedIndex == 1)
            {
                quickTree.ExpandAll();
            }

        }

        private void toolStripClearGlobalPar_Click(object sender, EventArgs e)
        {
            var globalEntry = quickVobMan.GetGlobalParentNode();

            if (globalEntry != null && globalEntry.quickNode != null)
            {
                quickTree.Nodes.Remove(globalEntry.quickNode);
                globalEntry.Clean();

            }

            Imports.Extern_CleanGlobalParent();
        }

        private void toolStripMenuRestorePos_Click(object sender, EventArgs e)
        {
            if (globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            uint vob = 0;

            uint.TryParse(tag, out vob);


            ConsoleEx.WriteLineGreen("RestorePos: vob " + Utils.ToHex(vob));

            Imports.Extern_RestorePosition(vob);
            OrbisNeu.form.Focus();

        }

        private void tempInvisibleToolStrip_Click(object sender, EventArgs e)
        {
            if (globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            uint vob = 0;

            uint.TryParse(tag, out vob);

            Imports.Extern_RemoveAsParent(vob);
        }

        private void comboBoxFilterVobsSelect_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox ch = sender as ComboBox;

            int index = ch.SelectedIndex;

            Imports.Extern_SetVobPickFilter(index);
        }

        private void globalTree_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                TryGetVobNode(globalTree.GetNodeAt(e.Location), out contextMenuParentVob);
            }

            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_VOBCATALOG_POLYSELECT_TURNOFF"));
                Imports.Extern_PrintRed();
                return;
            }


            switch (e.Button)
            {
                case MouseButtons.Middle:
                {

                        TreeNode node = globalTree.GetNodeAt(e.Location);

                        if (node != null)
                        {
                            // fix proper name for selected node
                            string text = node.Text;

                            if (text.Length == 0 || !text.Contains('('))
                            {
                                return;
                            }

                            int index = text.LastIndexOf('(');

                            text = text.Substring(0, index - 1);
                            text = text.Trim();

                            Utils.SetCopyText(text);
                        }
                        
                }
                    
                break;
            }
        }

        public void SaveVisualDialog(bool includeChildren)
        {
            if (globalTree.SelectedNode == null)
            {
                return;
            }

            TreeNode node = globalTree.SelectedNode;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }


            uint vob = 0;


            uint.TryParse(tag, out vob);

            if (vob == 0)
            {
                return;
            }


            saveFileDialogVobTree.Filter = Constants.FILE_FILTER_SAVE_ONLY_MESH;

            Imports.Stack_PushString("savedVobsVisualPath");
            Imports.Extern_GetSettingStr();
            string path = Imports.Stack_PeekString();

            string fileName = OrbisNeu.objTreeWin.globalTree.SelectedNode.Text;

            fileName = fileName.Replace(" (zCVob)", "");
            fileName = fileName.Replace(".3DS", "");

            if (fileName.Length == 0)
            {
                fileName = "VOBNAME";
            }

            if (path.Length == 0)
            {

                path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "..\\_work\\data\\meshes\\"));

                ConsoleEx.WriteLineRed(path);
            }


            saveFileDialogVobTree.InitialDirectory = Utils.GetInitialDirectory(path);


            saveFileDialogVobTree.RestoreDirectory = true;
            saveFileDialogVobTree.FileName = fileName + ".MSH";

            //Imports.Extern_BlockMouse(true);

            if (saveFileDialogVobTree.ShowDialog(this) == DialogResult.OK)
            {
                string pathSave = Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(saveFileDialogVobTree.FileName)));

                string selectedPath = Utils.FixPath(Path.GetFullPath(saveFileDialogVobTree.FileName));
                string appDirectory = Utils.FixPath(Path.GetDirectoryName(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath)))) + Constants.FILE_PATH_SAVE_VOB_MESH;

                Console.WriteLine(selectedPath);
                Console.WriteLine(appDirectory);

                if (!selectedPath.StartsWith(appDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(Localizator.Get("MSG_COMMON_FILE_PATH_SAVE_VOB_MESH"));
                    return;
                }
 


                Imports.Stack_PushString(pathSave);
                Imports.Stack_PushString("savedVobsVisualPath");
                Imports.Extern_SetSettingStr();




                FileInfo fi = new FileInfo(saveFileDialogVobTree.FileName);
                string filePath = fi.Name;

                Imports.Stack_PushString(filePath);

                Imports.Extern_SaveVobsVisualToFile(vob, includeChildren);
            }
        }
        private void allChildrenVobsToolStripMenuItem_Click(object sender, EventArgs e)
        {

            SaveVisualDialog(true);


        }

        private void onlyParentVobToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveVisualDialog(false);
        }

        private void globalTree_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            
        }

        private void createCONTEXTMENUTREECREATECAMERASTARTPOSVobToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            Imports.Extern_CreateVobSpacerCameraStartPos();

            OrbisNeu.form.Focus();
        }
    }

    internal sealed class GroupSelectionTreeView : TreeView
    {
        internal Func<Point, Keys, bool, bool> GroupClick;
        internal bool GroupMode { get; private set; }
        private HashSet<uint> groupSelection = new HashSet<uint>();

        internal void SetGroupSelection(bool active, HashSet<uint> selected)
        {
            bool changed = GroupMode != active || !groupSelection.SetEquals(selected);
            GroupMode = active;
            groupSelection = selected;
            DrawMode = active ? TreeViewDrawMode.OwnerDrawText : TreeViewDrawMode.Normal;
            if (changed) Invalidate();
        }

        internal bool IsGroupSelected(TreeNode node)
        {
            uint address;
            return GroupMode && node != null && node.Tag != null
                && uint.TryParse(node.Tag.ToString(), out address) && groupSelection.Contains(address);
        }

        protected override void OnDrawNode(DrawTreeNodeEventArgs e)
        {
            if (!GroupMode) { e.DrawDefault = true; return; }
            bool selected = IsGroupSelected(e.Node);
            Color back = selected ? (Theme.IsDark ? Theme.Accent : SystemColors.Highlight)
                : e.Node.BackColor.IsEmpty ? BackColor : e.Node.BackColor;
            Color fore = selected ? (Theme.IsDark ? Theme.FgPrimary : SystemColors.HighlightText)
                : e.Node.ForeColor.IsEmpty ? ForeColor : e.Node.ForeColor;
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Node.Text, e.Node.NodeFont ?? Font,
                e.Bounds, fore, back, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
                | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            if (Focused && e.Node == SelectedNode)
                ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, fore, back);
        }

        protected override void WndProc(ref Message message)
        {
            const int leftDown = 0x0201, leftDoubleClick = 0x0203;
            // Run before native selection, drag/drop and single-object callbacks.
            if ((message.Msg == leftDown || message.Msg == leftDoubleClick) && GroupClick != null)
            {
                int position = message.LParam.ToInt32();
                var point = new Point((short)(position & 0xffff), (short)(position >> 16));
                Keys modifiers = ModifierKeys & Keys.Alt;
                int buttons = message.WParam.ToInt32();
                if ((buttons & 0x0008) != 0) modifiers |= Keys.Control;
                if ((buttons & 0x0004) != 0) modifiers |= Keys.Shift;
                if (GroupClick(point, modifiers, message.Msg == leftDoubleClick))
                {
                    Focus();
                    message.Result = IntPtr.Zero;
                    return;
                }
            }
            base.WndProc(ref message);
        }
    }
}
