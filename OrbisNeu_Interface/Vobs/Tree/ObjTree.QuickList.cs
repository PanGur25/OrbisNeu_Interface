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
    // The tab with quick access to chosen vobs
    public partial class ObjTree
    {
        public static QuickVobsManager quickVobMan = null;


        public static int CreateAndGetFolderQuickTree(string className)
        {
            TreeNodeCollection nodes = OrbisNeu.objTreeWin.quickTree.Nodes;

            int classNameFoundPos = -1;

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Text == className)
                {
                    classNameFoundPos = i;
                    break;
                }
            }

            if (classNameFoundPos == -1)
            {

                TreeNode newNode = nodes.Add(className);
                newNode.Tag = Constants.TAG_FOLDER;
                newNode.ImageIndex = 0;
                newNode.SelectedImageIndex = 0;

                classNameFoundPos = newNode.Index;

                //ConsoleEx.WriteLineRed("CreateAndGetFolderQuickTree New: " + className);
            }

            return classNameFoundPos;
        }

        private void quickTree_BeforeCollapse(object sender, TreeViewCancelEventArgs e)
        {
            e.Cancel = true;
        }

        private void quickTree_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            TreeNode node = quickTree.SelectedNode;

            if (node == null) return;

            string tag = node.Tag.ToString();


            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }


            tabControlObjectList.SelectedIndex = 0;

            var globalEntry = quickVobMan.GetEntryByQuickNode(node);


            if (globalEntry != null)
            {
                globalTree.SelectedNode = globalEntry.realNode;
            }
           

            uint addr = Convert.ToUInt32(node.Tag);

            ConsoleEx.WriteLineGreen("OnSelectDoubleClick quickNode: vob " + Utils.ToHex(addr));

            Imports.Extern_SelectVob(addr);
            OrbisNeu.form.Focus();
        }


        void AddVobInQuickList(TreeNode node, uint vob)
        {
            if (!quickVobMan.AlreadyInList(vob))
            {
                var entry = quickVobMan.Add();

                TreeNodeCollection nodes = OrbisNeu.objTreeWin.quickTree.Nodes;

                int classNameFoundPos = -1;

                classNameFoundPos = CreateAndGetFolderQuickTree(Localizator.Get("QUICKVOBS_ACCESS"));

                TreeNode newNode = nodes[classNameFoundPos].Nodes.Add(node.Name);
                newNode.Tag = node.Tag;
                newNode.ImageIndex = 1;
                newNode.SelectedImageIndex = 1;
                newNode.Text = node.Text;

                entry.quickNode = newNode;
                entry.realNode = node;
            }
        }

        private void AddQuickVobToolStripMenuItem_Click(object sender, EventArgs e)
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

            AddVobInQuickList(node, vob);


        }

        private void toolStripMenuRemoveQuickVob_Click(object sender, EventArgs e)
        {
            TreeNode node = quickTree.SelectedNode;

            if (node == null) return;

            string tag = node.Tag.ToString();


            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            quickVobMan.RemoveByQuickNode(node);
            quickTree.Nodes.Remove(node);
        }

        private void quickTree_MouseClick(object sender, MouseEventArgs e)
        {
            
            
        }

        private void quickTree_MouseDown(object sender, MouseEventArgs e)
        {
            TreeNode node = quickTree.GetNodeAt(e.Location);

            if (node == null)
            {
                return;
            }

            string tag = node.Tag.ToString();


            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }


            uint addr = Convert.ToUInt32(node.Tag);

            ConsoleEx.WriteLineGreen("FastAccess select node: vob " + Utils.ToHex(addr));


            Imports.Extern_SelectVobSync(addr);

            OrbisNeu.form.Focus();
        }



        [DllExport]
        public static void AddVobToFastList()
        {
            var globalTree = OrbisNeu.objTreeWin.globalTree;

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


            uint vob = Imports.Stack_PeekUInt();

            uint.TryParse(tag, out vob);

            if (vob == 0)
            {
                return;
            }

            OrbisNeu.objTreeWin.AddVobInQuickList(node, vob);
        }
    }
}
