using SpacerUnion.Common;
using SpacerUnion.Windows;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Linq;
using static SpacerUnion.ObjTree;

namespace SpacerUnion
{
    // The tab with classes of vobs and models
    public partial class ObjectsWin
    {
        public static List<string> listVisualsVDF = new List<string>();
        public static List<string> listVisualsWORK = new List<string>();

        int onlyNameVisualSearch = 0;

        public void GetVdfArchivesList()
        {
            DirectoryInfo d = new DirectoryInfo(@"./Data/");

            FileInfo[] Files = d.GetFiles("*.vdf");

            comboBoxArchiveList.Items.Clear();

            comboBoxArchiveList.Items.Add("-");

            foreach (FileInfo file in Files)
            {
                comboBoxArchiveList.Items.Add(file.Name);
            }

            comboBoxArchiveList.SelectedIndex = 0;
        }

        public static HashSet<string> ignoreFileNameSet = new HashSet<string>()
        {
            ".WAV", ".DAT", ".D", ".FNT", ".BIN", ".ZEN", ".M3D", ".BMP", ".SGT",
            ".DLI", ".DLS", ".STY", ".PML", ".TXT", ".DLE", ".MI", ".DDS",
            ".TEX", ".FNT", ".DAT", ".MRM", ".ZEN", ".BIN", ".MDM", ".MAN", ".MDH", ".MSB", ".MAN1", ".MMB", ".WAV", ".MDL",
            ".DLL", ".M3D", ".BMP", ".MSH", ".MMS", ".TGA", ".MDS", ".SCC", ".3DS", ".SGT", ".DLS", ".STY", ".RAR", ".D",
            ".CSL", ".LSC", ".SRC", ".INF", ".INI", ".BAK", ".BIK", ".GSP", ".FBX", "", ".LNK", ".EXE", ".MOD", ".NSH",
            ".RTF", ".BAT", ".NSI", ".VM", ".PML", ".OPF", ".CONFIG", ".XML", ".ZMF", ".DLE", ".TXT", ".DLI", ".CFG",
            ".LOG", ".DLL2", ".EXP", ".IOBJ", ".IPDB", ".LIB", ".PDB", ".LAST", ".MTL", ".OBJ", ".PNG", ".MCACHE",
            ".VI", ".H", ".HLSL", ".FX", ".FXH", ".DDS", ".MI", ".JPG", ".MANIFEST", ".FLT", ".RPT", ".TLB",
            ".PATCH", ".SAV", ".BMP$",

            // ".TEX", ".MRM", ".MDM", ".MAN", ".MDH", ".MSB", ".MMB", ".MDL", ".MSH", ".MMS", ".MDS"
        };

        public static void AddVisualsFiles(string name, bool isVDF = true)
        {
            string fileName = name;

            if (Utils.IsFileAllowed(ref fileName))
            {
                if (isVDF)
                    ObjectsWin.listVisualsVDF.Add(fileName);
                else ObjectsWin.listVisualsWORK.Add(fileName);
            }
        }

        [DllExport]
        public static void AddVisualToListVDF()
        {
            string name = Imports.Stack_PeekString();

            AddVisualsFiles(Path.GetFileName(name).ToUpper());

        }

        [DllExport]
        public static void AddVisualToListWORK()
        {
            string name = Imports.Stack_PeekString();

            AddVisualsFiles(Path.GetFileName(name).ToUpper(), false);
        }



        [DllExport]
        public static void SortVisuals()
        {
            ObjectsWin.listVisualsVDF = ObjectsWin.listVisualsVDF.Distinct().ToList();
            ObjectsWin.listVisualsVDF.Sort();


            ObjectsWin.listVisualsWORK = ObjectsWin.listVisualsWORK.Distinct().ToList();
            ObjectsWin.listVisualsWORK.Sort();



            //UnionNET.partWin.labelSearchVisual.Text = "Поиск визуала. Всего: " + listVisualsVDF.Count + "/" + listVisualsWORK.Count;
            OrbisNeu.objectsWin.labelAllModels.Text = Localizator.Get("WIN_OBJ_ALLMODELS") + ": " + listVisualsVDF.Count + "/" + listVisualsWORK.Count;

            // new files belong to the search which is on the screen
            if (OrbisNeu.objectsWin.textBoxVisuals.Text.Length > 0) OrbisNeu.objectsWin.HandleTextChangeVisualSearch();
        }

        static int deep = 0;

        public static void FindClass(TreeNodeCollection nodes, string name, ZenGinClass entry)
        {


            if (entry.parentName == String.Empty)
            {
                TreeNode newNode = nodes.Add(name + entry.postFix);
                newNode.Tag = entry;
                OrbisNeu.objectsWin.comboBoxSearchClass.Items.Add(name);
                return;
            }

            deep++;

            for (int i = 0; i < nodes.Count; i++)
            {
                ZenGinClass objNode = nodes[i].Tag as ZenGinClass;

                if (objNode != null)
                {
                    if (objNode.name == entry.parentName)
                    {
                        TreeNode newNode = nodes[i].Nodes.Add(name + entry.postFix);
                        newNode.Tag = entry;

                        if (name != "oCNpc")
                        {
                            OrbisNeu.objectsWin.comboBoxSearchClass.Items.Add(new String('.', deep * 2) + name);
                        }

                    }
                }

                FindClass(nodes[i].Nodes, entry.name, entry);

            }
            deep--;


        }

        public class ZenGinClass
        {
            public string name;
            public string parentName;
            public string postFix;
            public TreeNode node;
        };


        static Dictionary<string, ZenGinClass> classesList = new Dictionary<string, ZenGinClass>();

        [DllExport]
        public static void FillClassNodes()
        {
            TreeNodeCollection nodes = OrbisNeu.objectsWin.classesTreeView.Nodes;

            foreach (var entry in classesList)
            {
                FindClass(nodes, entry.Key, entry.Value);
            }

            OrbisNeu.objectsWin.classesTreeView.ExpandAll();
            OrbisNeu.objectsWin.classesTreeView.SelectedNode = OrbisNeu.objectsWin.classesTreeView.Nodes[0];
            OrbisNeu.objectsWin.classesTreeView.SelectedNode.EnsureVisible();
            OrbisNeu.objectsWin.comboBoxSearchClass.SelectedIndex = 0;
        }

        [DllExport]
        public static void AddClassNode()
        {
            string postFixName = Imports.Stack_PeekString();
            string name = Imports.Stack_PeekString();
            string baseClassName = Imports.Stack_PeekString();



            classesList.Add(name, new ZenGinClass()
            {
                name = name,
                parentName = baseClassName,
                postFix = postFixName
            }
            );




            // ConsoleEx.WriteLineGreen(String.Format("prefixName: {0}, name: {1}, baseClassName: {2}", postFixName, name, baseClassName));

            return;
            /*

            if (name == baseClassName)
            {
                TreeNode node = nodes.Add(prefixName);
                node.Tag = name.ToString();
                return;
            }

            FindClass(nodes, prefixName, name);

            OrbisNeu.objectsWin.comboBoxSearchClass.Items.Add(name);
            OrbisNeu.objectsWin.comboBoxSearchClass.SelectedIndex = 0;

            OrbisNeu.objectsWin.classesTreeView.ExpandAll();
            OrbisNeu.objectsWin.classesTreeView.SelectedNode = OrbisNeu.objectsWin.classesTreeView.Nodes[0];
            OrbisNeu.objectsWin.classesTreeView.SelectedNode.EnsureVisible();
            */
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (classesTreeView.SelectedNode == null)
            {
                return;
            }

            ZenGinClass entry = classesTreeView.SelectedNode.Tag as ZenGinClass;

            if (entry == null)
            {
                return;
            }


            string name = entry.name;
            string vobName = textBoxVobName.Text.Trim();



            if (vobName.Length > 0 && !Utils.IsOnlyLatin(vobName) && Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
            {
                MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                return;
            }
            string visualVob = "";
            int isDyn = Convert.ToInt32(checkBoxDynStat.Checked);
            int isStat = Convert.ToInt32(checkBoxStaStat.Checked);


            if (listBoxVisuals.SelectedItem != null)
            {
                visualVob = listBoxVisuals.GetItemText(listBoxVisuals.SelectedItem);
            }


            ConsoleEx.WriteLineGreen("OnCreateVob: ClassDef: " + name);

            if (name == "oCItem" || name == "zCVobWaypoint" || name == "zCVobSpot" || name == "zCCSCamera" || name == "zCCamTrj_KeyFrame")
            {
                MessageBox.Show(Localizator.Get("WIN_OBJ_TYPE_CANTHERE"));
                return;
            }

            textBoxVobName.Text = "";


            // stack protocol of Extern_CreateNewVobVisual (engine reads LIFO):
            // aniModeStrength (float), aniMode (int), isStaticVob (int), name, vobName, visual
            Imports.Stack_PushString(visualVob);
            Imports.Stack_PushString(vobName);
            Imports.Stack_PushString(name);
            Imports.Stack_PushInt(0); //isStaticVob
            Imports.Stack_PushInt(0); //aniMode
            Imports.Stack_PushFloat(0f); //aniModeStrength
            Imports.Extern_CreateNewVobVisual(isDyn, isStat);



        }

        private void classesTreeView_DrawNode(object sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null) return;

            // if treeview's HideSelection property is "True", 
            // this will always returns "False" on unfocused treeview
            var selected = (e.State & TreeNodeStates.Selected) == TreeNodeStates.Selected;
            var unfocused = !e.Node.TreeView.Focused;

            // we need to do owner drawing only on a selected node
            // and when the treeview is unfocused, else let the OS do it for us
            if (selected && unfocused)
            {
                var font = e.Node.NodeFont ?? e.Node.TreeView.Font;
                e.Graphics.FillRectangle(SystemBrushes.Highlight, e.Bounds);
                TextRenderer.DrawText(e.Graphics, e.Node.Text, font, e.Bounds, SystemColors.HighlightText, TextFormatFlags.GlyphOverhangPadding);
            }
            else
            {
                e.DrawDefault = true;
            }
        }

        void HandleTextChangeVisualSearch(bool keyPressed = false)
        {

            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            bool checkBoxDebugSearch = OrbisNeu.vobCatForm.checkBoxDebugSearch.Checked;

            string strToFind = textBoxVisuals.Text.Trim().ToUpper();

            // if empty text => no search if it is not a key ENTER pressed
            if (strToFind.Length == 0 && !keyPressed)
            {
                return;
            }

            if (checkBoxSearchOnly3DS.Checked && !strToFind.Contains("3DS"))
            {
                strToFind += ".*3DS";
            }

            //ConsoleEx.WriteLineRed(strToFind);

            Regex regEx = null;

            try
            {
                regEx = new Regex(@strToFind, RegexOptions.IgnoreCase | RegexOptions.Compiled);
            }
            catch (ArgumentException)
            {
                MessageBox.Show(Localizator.Get("BAD_REGEX"));
                return;
            }

            listBoxVisuals.BeginUpdate();

            listBoxVisuals.Items.Clear();

            if (radioButtonVdf.Checked)
            {
                for (int i = 0; i < listVisualsVDF.Count; i++)
                {

                    if (regEx.IsMatch(listVisualsVDF[i]))
                    {

                        if (comboBoxArchiveList.SelectedIndex > 0)
                        {
                            string searchArchive = comboBoxArchiveList.GetItemText(comboBoxArchiveList.SelectedItem);

                            if (searchArchive.Length > 0)
                            {
                                Imports.Stack_PushString(listVisualsVDF[i]);
                                Imports.Stack_PushString(searchArchive);

                                if (Imports.Extern_VisualIsInVDF() == 1)
                                {
                                    if (checkBoxDebugSearch)
                                    {
                                        var name = listVisualsVDF[i];

                                        var entry = OrbisNeu.vobCatForm.vobMan.GetByVisual(name);

                                        if (entry != null)
                                        {
                                            //ConsoleEx.WriteLineRed(String.Format("{0} / {1}", name, entry.Visual));
                                        }
                                        else
                                        {
                                            listBoxVisuals.Items.Add(name);
                                        }
                                    }
                                    else
                                    {
                                        listBoxVisuals.Items.Add(listVisualsVDF[i]);
                                    }

                                }
                            }
                        }
                        else
                        {

                            if (checkBoxDebugSearch)
                            {
                                var name = listVisualsVDF[i];

                                var entry = OrbisNeu.vobCatForm.vobMan.GetByVisual(name);

                                if (entry != null)
                                {
                                    //ConsoleEx.WriteLineRed(String.Format("{0} / {1}", name, entry.Visual));
                                }
                                else
                                {
                                    listBoxVisuals.Items.Add(name);
                                }

                            }
                            else
                            {
                                listBoxVisuals.Items.Add(listVisualsVDF[i]);
                            }

                        }
                    }
                }
            }
            else
            {
                for (int i = 0; i < listVisualsWORK.Count; i++)
                {
                    if (regEx.IsMatch(listVisualsWORK[i]))
                    {

                        if (checkBoxDebugSearch)
                        {
                            var name = listVisualsWORK[i];

                            var entry = OrbisNeu.vobCatForm.vobMan.GetByVisual(name);

                            if (entry != null)
                            {
                                //ConsoleEx.WriteLineRed(String.Format("{0} / {1}", name, entry.Visual));
                            }
                            else
                            {
                                listBoxVisuals.Items.Add(name);
                            }

                        }
                        else
                        {
                            listBoxVisuals.Items.Add(listVisualsWORK[i]);
                        }


                    }
                }
            }


            OrbisNeu.objectsWin.labelSearchVisual.Text = Localizator.Get("WIN_OBJ_SEARCHVISUAL_ALL") + ": " + listBoxVisuals.Items.Count;

            listBoxVisuals.EndUpdate();
        }

        private void textBoxVisuals_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

        }

        private void button7_Click(object sender, EventArgs e)
        {
            listBoxVisuals.Items.Clear();
            listBoxVisuals.ClearSelected();
            textBoxVisuals.Clear();

            OrbisNeu.objectsWin.labelSearchVisual.Text = Localizator.Get("WIN_OBJ_ALLMODELS");

            string visual = "";


            Imports.Stack_PushString(visual);
            Imports.Extern_RenderSelectedVob();


        }

        private void checkBoxDyn_CheckedChanged(object sender, EventArgs e)
        {
            //CheckBox cb = sender as CheckBox;

            //triggerEntry.dynColl = cb.Checked;

            //ObjectsWindow.ChangeProp("cdDyn", Convert.ToInt32(triggerEntry.dynColl).ToString());


            //Imports.Extern_SetCollTrigger(0, Convert.ToInt32(triggerEntry.dynColl));
        }

        private void checkBoxStat_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;

            triggerEntry.statColl = cb.Checked;

            ObjectsWindow.ChangeProp("cdStatic", Convert.ToInt32(triggerEntry.statColl).ToString());

            Imports.Extern_SetCollTrigger(1, Convert.ToInt32(triggerEntry.statColl));
        }


        private void listBoxVisuals_SelectedIndexChanged(object sender, EventArgs e)
        {

            if (listBoxVisuals.SelectedItem != null && checkBoxShowPreview.Checked)
            {
                string visual = listBoxVisuals.GetItemText(listBoxVisuals.SelectedItem);


                bool hadFocus = listBoxVisuals.Focused;

                if (OrbisNeu.grassWin.checkBoxGrassWinCopyName.Checked)
                {
                    if (Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
                    {
                        if (visual.Length > 0 && Utils.IsOnlyLatin(visual))
                        {
                            OrbisNeu.grassWin.textBoxGrassWinModel.Text = visual;
                            OrbisNeu.grassWin.buttonGrassWinApply_Click(null, null);
                        }
                    }
                    else
                    {
                        OrbisNeu.grassWin.textBoxGrassWinModel.Text = visual;
                        OrbisNeu.grassWin.buttonGrassWinApply_Click(null, null);
                    }
                }

                Imports.Stack_PushString(visual);
                Imports.Extern_RenderSelectedVob();

               
                if (hadFocus)
                {
                    listBoxVisuals.Focus();
                }
            }

            /*
            if (listBoxVisuals.SelectedItem != null && checkBoxShowPreview.Checked)
            {
                string visual = listBoxVisuals.GetItemText(listBoxVisuals.SelectedItem);


                if (OrbisNeu.grassWin.checkBoxGrassWinCopyName.Checked)
                {
                    if (Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
                    {
                        if (visual.Length > 0 && Utils.IsOnlyLatin(visual))
                        {
                            OrbisNeu.grassWin.textBoxGrassWinModel.Text = visual;
                            OrbisNeu.grassWin.buttonGrassWinApply_Click(null, null);
                        }
                    }
                    else
                    {
                        OrbisNeu.grassWin.textBoxGrassWinModel.Text = visual;
                        OrbisNeu.grassWin.buttonGrassWinApply_Click(null, null);
                    }

                }

                Imports.Stack_PushString(visual);
                Imports.Extern_RenderSelectedVob();



                OrbisNeu.form.Focus();
            }
            */

        }

        private void checkBoxShowPreview_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox ch = sender as CheckBox;


            Imports.Stack_PushString("showModelPreview");
            Imports.Extern_SetSetting(Convert.ToInt32(ch.Checked));


            if (!ch.Checked)
            {
                string visual = "";


                Imports.Stack_PushString(visual);
                Imports.Extern_RenderSelectedVob();

                //OrbisNeu.form.Focus();
            }
            else
            {
                if (listBoxVisuals.SelectedItem != null)
                {
                    string visual = listBoxVisuals.GetItemText(listBoxVisuals.SelectedItem);

                    Imports.Stack_PushString(visual);
                    Imports.Extern_RenderSelectedVob();



                    //OrbisNeu.form.Focus();
                }

            }
        }

        private void checkBoxSearchOnly3DS_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox ch = sender as CheckBox;
            Imports.Stack_PushString("searchOnly3DS");

            Imports.Extern_SetSetting(Convert.ToInt32(ch.Checked));

            textBoxVisuals_TextChanged(null, null);
        }

        private void listBoxVisuals_MouseClick(object sender, MouseEventArgs e)
        {
        
        }

        private void listBoxVisuals_MouseDown(object sender, MouseEventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (e.Button == MouseButtons.Middle && lb != null)
            {

                int index = lb.IndexFromPoint(e.Location);

                if (index >= 0 && lb.Items.Count > 0)
                {
                    string visual = lb.GetItemText(lb.Items[index]);
                    Utils.SetCopyText(visual);
                }

            }
        }

        private void listBoxVisuals_KeyDown(object sender, KeyEventArgs e)
        {
           
        }

        private void listBoxVisuals_KeyPress(object sender, KeyPressEventArgs e)
        {
            //ConsoleEx.WriteLineRed("listBoxVisuals_KeyPress");
        }

        private void textBoxVisuals_TextChanged(object sender, EventArgs e)
        {
            HandleTextChangeVisualSearch();
        }

        private void radioButtonVdf_CheckedChanged(object sender, EventArgs e)
        {
            HandleTextChangeVisualSearch();
        }

        private void radioButtonWork_CheckedChanged(object sender, EventArgs e)
        {
            HandleTextChangeVisualSearch();
        }

        private void checkBoxIgnorePreset_CheckStateChanged(object sender, EventArgs e)
        {
            Imports.Stack_PushString("bIgnoreLightPresetIfVobSelected");
            Imports.Extern_SetSetting(Convert.ToInt32(checkBoxIgnorePreset.Checked));
        }
    }
}
