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
    // The tab with materials
    public partial class ObjTree
    {
        public static Dictionary<uint, TreeEntry> matEntries = new Dictionary<uint, TreeEntry>();



        [DllExport]
        public static void OnSelectMaterial(uint ptr)
        {
            /*
            if (ptr == 0)
            {
                return;
            }

            //ConsoleEx.WriteLineGreen("OnSelectMaterial: " + Utils.ToHex(ptr));


            TreeEntry entry = null;


            entry = matEntries
                    .Where(x => x.Value.zCVob == ptr)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();

            if (entry != null)
            {
                if (entry.node != null)
                {
                    OrbisNeu.objTreeWin.matTree.SelectedNode = entry.node;
                }
                else
                {
                    Utils.Error("OnSelectMaterial: entry.node is null, key/addr/vob is " + Utils.ToHex(ptr));
                }

            }
            else
            {
                Utils.Error("OnSelectMaterial: No key/addr/vob found in matEntries. Key: " + Utils.ToHex(ptr));
            }
            */
        }


        //================================================================

            /*
        public static int CreateAndGetFolderMat(string className)
        {

            TreeNodeCollection nodes = OrbisNeu.objTreeWin.matTree.Nodes;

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
            }

            return classNameFoundPos;
        }

    */


       

        

        private void matTree_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            /*
            TreeNode node = matTree.SelectedNode;

            if (node == null) return;

            string tag = node.Tag.ToString();

            if (tag.Length == 0 || tag == Constants.TAG_FOLDER)
            {
                return;
            }

            uint addr = Convert.ToUInt32(node.Tag);

            ConsoleEx.WriteLineGreen("OnSelectDoubleClick node: material " + Utils.ToHex(addr));

            Imports.Extern_SelectMat(addr);
            OrbisNeu.form.Focus();
            */
        }

        private void buttonSortMatTree_Click(object sender, EventArgs e)
        {
           // matTree.Sort();
        }

        private void buttonCollapseMatTree_Click(object sender, EventArgs e)
        {
           // matTree.CollapseAll();
        }

        private void buttonExpandMatTree_Click(object sender, EventArgs e)
        {
           // matTree.ExpandAll();
        }

        private void matTree_MouseClick(object sender, MouseEventArgs e)
        {
            //matTree_MouseDoubleClick(null, e);
        }
    }
}
