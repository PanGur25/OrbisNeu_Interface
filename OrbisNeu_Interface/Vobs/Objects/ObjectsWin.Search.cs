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
    // The tab with search, conversion and comparison of vobs
    public partial class ObjectsWin
    {
        static List<CProperty> searchProps = new List<CProperty>();
        static List<CProperty> compareProps = new List<CProperty>();
        static List<CProperty> newProps = new List<CProperty>();
        static List<CProperty> convertProps = new List<CProperty>();
        static int convertLogCount = 0;


        // suppresses tree refill by radio buttons during Reset() (location reload)
        private bool dontUpdateConvertRadio = false;

        // suppresses the replace combo handler side effects (radio switch to "New")
        // while the default target class is auto-selected
        private bool dontUpdateConvertTargetCombo = false;




        static Dictionary<string, FolderEntry> folders = new Dictionary<string, FolderEntry>();
        static string currentFolderName = "";
        static TPropEditType currentFieldtype;


        static Dictionary<string, FolderEntry> foldersCompare = new Dictionary<string, FolderEntry>();
        static string currentFolderNameCompare = "";

        static Dictionary<string, FolderEntry> foldersConvert = new Dictionary<string, FolderEntry>();
        static string currentFolderNameConvert = "";



        static Dictionary<string, FolderEntry> foldersConvertVob = new Dictionary<string, FolderEntry>();
        static string currentFolderNameConvertVob = "";


        public static List<uint> searchResultVobsAddr = new List<uint>();
        public static List<string> searchResultVobsNamesTemp = new List<string>();
        public static string replaceZenPath = "";


        private void CleanNewProps()
        {
            treeViewSearchClass.Nodes.Clear();
            currentFolderNameConvert = String.Empty;
            foldersConvert.Clear();
            newProps.Clear();
        }

        private void CleanFindProps()
        {
            treeViewSearchClass.Nodes.Clear();
            currentFolderName = String.Empty;
            folders.Clear();
            searchProps.Clear();
        }


        public void FillClassFields(string inputStr, bool clean = true)
        {

            if (clean)
            {
                CleanFindProps();
            }
            else
            {
                treeViewSearchClass.Nodes.Clear();
                currentFolderName = String.Empty;
                folders.Clear();
            }

            TreeNode showFirst = null;


            if (inputStr.Length == 0)
            {
                return;
            }

            CProperty.originalStrSearchWindow = inputStr;
            string[] words = inputStr.Replace("\t", "").Split('\n');

            for (int i = 0; i < words.Length; i++)
            {
                words[i] = words[i].Trim();

                if (words[i].Length == 0 || words[i].Contains('[') || (!words[i].Contains(':') || !words[i].Contains('=')))
                {
                    continue;
                }

                if (words[i].Contains("groupBegin"))
                {
                    string folderName = words[i].Substring(0, words[i].IndexOf('='));

                    FolderEntry f = new FolderEntry();
                    f.parent = currentFolderName;


                    if (currentFolderName == "")
                    {
                        TreeNode node = treeViewSearchClass.Nodes.Add(folderName);
                        node.Tag = Constants.TAG_FOLDER;
                        f.node = node;
                    }
                    else
                    {
                        for (int j = 0; j < treeViewSearchClass.Nodes.Count; j++)
                        {
                            if (treeViewSearchClass.Nodes[j].Text == currentFolderName)
                            {
                                TreeNode node = treeViewSearchClass.Nodes[j].Nodes.Add(folderName);
                                node.Tag = Constants.TAG_FOLDER;
                                f.node = node;
                                break;
                            }
                        }
                    }

                    folders.Add(folderName, f);
                    currentFolderName = folderName;
                    continue;
                }

                if (words[i].Contains("groupEnd"))
                {
                    currentFolderName = folders[currentFolderName].parent;
                    continue;
                }

                if (clean)
                {
                    CProperty prop = new CProperty();
                    prop.Name = words[i].Substring(0, words[i].IndexOf('='));
                    prop.GroupName = currentFolderName;

                    int pos = words[i].IndexOf('=');
                    int pos2 = words[i].IndexOf(':');

                    prop.SetType(words[i].Substring(pos + 1, pos2 - pos - 1));

                    pos = words[i].IndexOf(':');

                    prop.SetValue(words[i].Substring(pos + 1, words[i].Length - pos - 1));

                    if (currentFolderName != "")
                    {
                        prop.node = folders[currentFolderName].node;
                    }

                    searchProps.Add(prop);
                }
                else
                {
                    CProperty prop = searchProps.Where(x => x.Name == words[i].Substring(0, words[i].IndexOf('='))).ToArray()[0];

                    if (prop != null && currentFolderName != "")
                    {
                        prop.node = folders[currentFolderName].node;
                    }
                }


            }


            for (int i = 0; i < searchProps.Count; i++)
            {
                TreeNode baseNode = searchProps[i].node;

                if (baseNode != null)
                {
                    TreeNode node = baseNode.Nodes.Add(searchProps[i].Name + ": " + searchProps[i].ShowValue());
                    node.SelectedImageIndex = 5;
                    node.ImageIndex = 5;
                    node.Tag = i;
                    searchProps[i].ownNode = node;

                    if (searchProps[i].Name == "vobName")
                    {
                        showFirst = node;
                    }
                }
                else
                {
                    TreeNode node = treeViewSearchClass.Nodes.Add(searchProps[i].Name + ": " + searchProps[i].ShowValue());
                    node.SelectedImageIndex = 5;
                    node.ImageIndex = 5;
                    node.Tag = i;
                    searchProps[i].ownNode = node;
                    if (searchProps[i].Name == "vobName")
                    {
                        showFirst = node;
                    }
                }

                if (searchProps[i].selectedForSearch)
                {
                    TreeNode node = searchProps[i].ownNode;

                    node.Text = searchProps[i].Name + ": " + searchProps[i].ShowValue();
                    node.SelectedImageIndex = 4;
                    node.ImageIndex = 4;
                }
            }


            treeViewSearchClass.ExpandAll();

            for (int j = 0; j < folders.Count; j++)
            {
                if (folders.ElementAt(j).Key == "Internals")
                {
                    folders.ElementAt(j).Value.node.Collapse();
                }
            }

            if (showFirst != null)
            {
                treeViewSearchClass.SelectedNode = showFirst;
            }
        }


        // builds one CProperty from an archive line ("name: type = value")
        private CProperty BuildConvertProp(string word, string groupName)
        {
            CProperty prop = new CProperty();
            prop.Name = word.Substring(0, word.IndexOf('='));
            prop.GroupName = groupName;

            int pos = word.IndexOf('=');
            int pos2 = word.IndexOf(':');

            prop.SetType(word.Substring(pos + 1, pos2 - pos - 1));
            pos = word.IndexOf(':');
            prop.SetValue(word.Substring(pos + 1, word.Length - pos - 1));

            return prop;
        }

        public void FillClassFieldsConvert(string inputStr, bool clean = true)
        {
            if (clean)
            {
                CleanNewProps();
            }
            else
            {
                treeViewSearchClass.Nodes.Clear();
                currentFolderNameConvert = String.Empty;
                foldersConvert.Clear();
            }

            TreeNode showFirst = null;


            if (inputStr.Length == 0)
            {
                return;
            }

            string[] words = inputStr.Replace("\t", "").Split('\n');

            for (int i = 0; i < words.Length; i++)
            {
                words[i] = words[i].Trim();

                if (words[i].Length == 0 || words[i].Contains('[') || (!words[i].Contains(':') || !words[i].Contains('=')))
                {
                    continue;
                }

                if (words[i].Contains("groupBegin"))
                {
                    string folderName = words[i].Substring(0, words[i].IndexOf('='));

                    FolderEntry f = new FolderEntry();
                    f.parent = currentFolderNameConvert;


                    if (currentFolderNameConvert == "")
                    {
                        TreeNode node = treeViewSearchClass.Nodes.Add(folderName);
                        node.Tag = Constants.TAG_FOLDER;
                        f.node = node;
                    }
                    else
                    {
                        for (int j = 0; j < treeViewSearchClass.Nodes.Count; j++)
                        {
                            if (treeViewSearchClass.Nodes[j].Text == currentFolderNameConvert)
                            {
                                TreeNode node = treeViewSearchClass.Nodes[j].Nodes.Add(folderName);
                                node.Tag = Constants.TAG_FOLDER;
                                f.node = node;
                                break;
                            }
                        }
                    }

                    foldersConvert.Add(folderName, f);
                    currentFolderNameConvert = folderName;
                    continue;
                }

                if (words[i].Contains("groupEnd"))
                {
                    currentFolderNameConvert = foldersConvert[currentFolderNameConvert].parent;
                    continue;
                }


                if (clean)
                {
                    CProperty prop = BuildConvertProp(words[i], currentFolderNameConvert);

                    if (currentFolderNameConvert != "")
                    {
                        prop.node = foldersConvert[currentFolderNameConvert].node;
                    }

                    newProps.Add(prop);
                }
                else
                {
                    CProperty[] matches = newProps
                        .Where(x => x.Name == words[i].Substring(0, words[i].IndexOf('=')))
                        .ToArray();

                    if (matches.Length > 0)
                    {
                        CProperty prop = matches[0];

                        if (currentFolderNameConvert != "")
                        {
                            prop.node = foldersConvert[currentFolderNameConvert].node;
                        }
                    }
                    else
                    {
                        // no such prop in newProps (empty or stale list, e.g. the
                        // default target was auto-selected without a clean fill):
                        // build it like clean mode instead of crashing on [0]
                        CProperty prop = BuildConvertProp(words[i], currentFolderNameConvert);

                        if (currentFolderNameConvert != "")
                        {
                            prop.node = foldersConvert[currentFolderNameConvert].node;
                        }

                        newProps.Add(prop);
                    }
                }


            }


            for (int i = 0; i < newProps.Count; i++)
            {
                TreeNode baseNode = newProps[i].node;

                if (baseNode != null)
                {
                    TreeNode node = baseNode.Nodes.Add(newProps[i].Name + ": " + newProps[i].ShowValue());
                    node.SelectedImageIndex = 5;
                    node.ImageIndex = 5;
                    node.Tag = i;
                    newProps[i].ownNode = node;

                    if (newProps[i].Name == "vobName")
                    {
                        showFirst = node;
                    }
                }
                else
                {
                    TreeNode node = treeViewSearchClass.Nodes.Add(newProps[i].Name + ": " + newProps[i].ShowValue());
                    node.SelectedImageIndex = 5;
                    node.ImageIndex = 5;
                    node.Tag = i;
                    newProps[i].ownNode = node;

                    if (newProps[i].Name == "vobName")
                    {
                        showFirst = node;
                    }
                }

                if (newProps[i].selectedForSearch)
                {
                    TreeNode node = newProps[i].ownNode;

                    node.Text = newProps[i].Name + ": " + newProps[i].ShowValue();
                    node.SelectedImageIndex = 3;
                    node.ImageIndex = 3;
                }
            }


            treeViewSearchClass.ExpandAll();

            for (int j = 0; j < foldersConvert.Count; j++)
            {
                if (foldersConvert.ElementAt(j).Key == "Internals")
                {
                    foldersConvert.ElementAt(j).Value.node.Collapse();
                }
            }

            if (showFirst != null)
            {
                treeViewSearchClass.SelectedNode = showFirst;
            }

        }
        //

        // Classes forbidden for conversion: vobs of these classes (and their
        // subclasses) can neither be a conversion source nor a conversion target.
        static readonly HashSet<string> convertForbiddenClasses = new HashSet<string>
        {
            "zCZone",
            "zCVobWaypoint",
            "zCVobSpot",
            "zCVobStartpoint",
            "zCVobLight",
            "zCCSCamera",
            "zCCamTrj_KeyFrame",
            "oCDummyVobGenerator",
            "oCVisualFX",
            "zCEarthquake",
            "zCMusicControler",
            "zCVobLensFlare",
            "zCVobScreenFX",
            "zCVobStair",
            "zCTouchAnimate",
            "zCTouchAnimateSound",
            "zCTouchDamage",
            "zCVobLevelCompo",
        };

        // True if the class (or any of its base classes) is forbidden for
        // conversion. Strips hierarchy dots and postfixes like " [abstract class]".
        public static bool IsConvertForbiddenClass(string className)
        {
            if (string.IsNullOrEmpty(className))
            {
                return false;
            }

            string name = className.Replace(".", "").Trim();

            int bracketPos = name.IndexOf('[');
            if (bracketPos >= 0) name = name.Substring(0, bracketPos).Trim();

            int parenPos = name.IndexOf('(');
            if (parenPos >= 0) name = name.Substring(0, parenPos).Trim();

            // walk the hierarchy up: subclasses of a forbidden class are forbidden too
            string cur = name;
            int guard = 0;

            while (cur.Length > 0 && guard < 100)
            {
                if (convertForbiddenClasses.Contains(cur))
                {
                    return true;
                }

                ZenGinClass parent;
                if (!classesList.TryGetValue(cur, out parent) || parent.parentName == null)
                {
                    break;
                }

                cur = parent.parentName;
                guard++;
            }

            return false;
        }

        [DllExport]
        public static void AddSubClassConvert()
        {
            string value = Imports.Stack_PeekString();

            // forbidden classes are not offered as conversion targets
            if (IsConvertForbiddenClass(value))
            {
                return;
            }

            OrbisNeu.objectsWin.comboBoxSearchClassReplace.Items.Add(value);
        }


        // fills the target class combo from the source class and pre-selects zCVob
        private void FillConvertTargetCombo()
        {
            string selectedClass = comboBoxSearchClass.Text.Replace(".", "").Trim();

            if (selectedClass.Length == 0)
                return;

            comboBoxSearchClassReplace.Items.Clear();

            Imports.Stack_PushString(selectedClass);
            Imports.Extern_GetConvertSubClasses();

            // default conversion target: zCVob pre-selected, so conversion works
            // without manually opening the target combo
            dontUpdateConvertTargetCombo = true;

            int targetIndex = -1;

            for (int i = 0; i < comboBoxSearchClassReplace.Items.Count; i++)
            {
                if (comboBoxSearchClassReplace.Items[i].ToString().Replace(".", "").Trim() == "zCVob")
                {
                    targetIndex = i;
                    break;
                }
            }

            if (targetIndex >= 0)
            {
                // visual selection only: the engine target (cur_vob_convert) is set
                // by the "New" radio / target combo handlers, so "Old" mode stays
                // a plain search
                comboBoxSearchClassReplace.SelectedIndex = targetIndex;
            }

            dontUpdateConvertTargetCombo = false;
        }

        private void comboBoxSearchClass_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox cb = sender as ComboBox;

            if (!OrbisNeu.isInit)
            {
                return;
            }

            string selectedClass = cb.Text.Replace(".", "").Trim();
            // ConsoleEx.WriteLineRed(selectedClass);

            bool debug = false; // debug output to console
            if (debug) ConsoleEx.WriteLineGreen("[CONVERT] search class selected: '" + selectedClass + "'");

            Imports.Stack_PushString(selectedClass);
            Imports.Extern_GetClassFields(false);

            string result = Imports.Stack_PeekString();


            FillClassFields(result);

            FillConvertTargetCombo();

            radioButtonConvertOld.Checked = true;

            //searchProps
            //ConsoleEx.WriteLineRed(result);
        }

        private void treeViewSearchClass_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            int index = 0;
            TreeNode node = e.Node;


            int.TryParse(node.Tag.ToString(), out index);

            // ConsoleEx.WriteLineRed("ModeMouseDoubleClick index: " + index);

            if (index >= 0 && node.Tag != null && node.Tag.ToString() != Constants.TAG_FOLDER)
            {

                CProperty prop = null;

                if (radioButtonConvertOld.Checked)
                {
                    if (index >= searchProps.Count) return;
                    prop = searchProps[index];
                    if (prop.selectedForSearch)
                    {
                        prop.selectedForSearch = false;
                        node.Text = prop.Name + ": " + prop.ShowValue();
                        node.SelectedImageIndex = 5;
                        node.ImageIndex = 5;

                    }
                    else
                    {
                        prop.selectedForSearch = true;
                        node.Text = prop.Name + ": " + prop.ShowValue();
                        node.SelectedImageIndex = 4;
                        node.ImageIndex = 4;
                    }
                }
                else
                {
                    if (index >= newProps.Count) return;
                    prop = newProps[index];

                    if (prop.selectedForSearch)
                    {
                        prop.selectedForSearch = false;
                        node.Text = prop.Name + ": " + prop.ShowValue();
                        node.SelectedImageIndex = 5;
                        node.ImageIndex = 5;

                    }
                    else
                    {
                        prop.selectedForSearch = true;
                        node.Text = prop.Name + ": " + prop.ShowValue();
                        node.SelectedImageIndex = 3;
                        node.ImageIndex = 3;
                    }
                }



            }
        }

        public void HideAllInput()
        {
            textBoxSearchVobs.Visible = false;
            textBoxVecSearch0.Visible = false;
            textBoxVecSearch1.Visible = false;
            textBoxVecSearch2.Visible = false;
            comboBoxPropsEnumSearch.Visible = false;

            dontUpdateNumType = true;


            panelRadioNumType.Visible = false;

            dontUpdateNumType = false;
        }

        private void treeViewSearchClass_AfterSelect(object sender, TreeViewEventArgs e)
        {
            TreeNode node = e.Node;
            int index = 0;

            //ConsoleEx.WriteLineRed(node.Tag.ToString());



            if (node.Tag != null && node.Tag.ToString() != Constants.TAG_FOLDER)
            {
                int.TryParse(node.Tag.ToString(), out index);



                if (index >= 0)
                {

                    HideAllInput();


                    CProperty prop = null;
                    //ConsoleEx.WriteLineRed("try index: " + index);


                    if (radioButtonConvertOld.Checked)
                    {
                        if (index < searchProps.Count) prop = searchProps[index];
                    }
                    else
                    {
                        if (index < newProps.Count) prop = newProps[index];
                    }

                    // the tree may be filled with fields of another class
                    // (radio "New" + searchProps list) - then prop stays null
                    if (prop == null)
                    {
                        return;
                    }


                    if (prop.type == TPropEditType.PETstring || prop.type == TPropEditType.PETraw || prop.type == TPropEditType.PETint
                        || prop.type == TPropEditType.PETfloat
                        || prop.type == TPropEditType.PETcolor
                        )
                    {
                        textBoxSearchVobs.Visible = true;
                        textBoxSearchVobs.Text = prop.value;

                        if (prop.type == TPropEditType.PETstring || prop.type == TPropEditType.PETraw || prop.type == TPropEditType.PETcolor)
                        {
                            textBoxSearchVobs.Width = 300;
                        }
                        else if (prop.type == TPropEditType.PETint || prop.type == TPropEditType.PETfloat)
                        {
                            textBoxSearchVobs.Width = 75;


                            dontUpdateNumType = true;

                            panelRadioNumType.Visible = true;


                            radioButtonSearchEquals.Checked = true;

                            dontUpdateNumType = false;

                        }
                    }

                    if (prop.type == TPropEditType.PETvec3)
                    {
                        textBoxVecSearch0.Visible = true;
                        textBoxVecSearch1.Visible = true;
                        textBoxVecSearch2.Visible = true;

                        string[] arr = prop.value.Split(' ');

                        textBoxVecSearch0.Text = arr[0];
                        textBoxVecSearch1.Text = arr[1];
                        textBoxVecSearch2.Text = arr[2];

                    }

                    if (prop.type == TPropEditType.PETenum)
                    {
                        comboBoxPropsEnumSearch.Visible = true;
                        comboBoxPropsEnumSearch.Items.Clear();
                        comboBoxPropsEnumSearch.Items.AddRange(prop.enumArray.ToArray());
                        comboBoxPropsEnumSearch.SelectedIndex = prop.GetCurrentEnumIndex();
                    }

                    if (prop.type == TPropEditType.PETbool)
                    {
                        comboBoxPropsEnumSearch.Visible = true;
                        comboBoxPropsEnumSearch.Items.Clear();
                        comboBoxPropsEnumSearch.Items.Add("FALSE");
                        comboBoxPropsEnumSearch.Items.Add("TRUE");

                        if (prop.value == "0")
                        {
                            comboBoxPropsEnumSearch.SelectedIndex = 0;
                        }
                        else
                        {
                            comboBoxPropsEnumSearch.SelectedIndex = 1;
                        }
                    }

                    //MessageBox.Show("after");

                    currentFieldtype = prop.type;

                    //Label_Backup.Text = Localizator.Get("Label_Backup") + ": " + prop.ShowBackupValue();


                }
            }
        }

        /*
         * 
         * treeViewSearchClass.Nodes.Clear();
            currentFolderName = String.Empty;
            folders.Clear();
            searchProps.Clear();
         * 
         * */
        private void comboBoxPropsEnumSearch_SelectedIndexChanged(object sender, EventArgs e)
        {
            TreeNode node = treeViewSearchClass.SelectedNode;

            if (node != null)
            {
                int index = 0;

                if (node.Tag != null && node.Tag.ToString() != Constants.TAG_FOLDER)
                {
                    int.TryParse(node.Tag.ToString(), out index);

                    if (index >= 0)
                    {

                        CProperty prop = null;

                        if (radioButtonConvertOld.Checked)
                        {
                            if (index < searchProps.Count) prop = searchProps[index];
                        }
                        else
                        {
                            if (index < newProps.Count) prop = newProps[index];
                        }

                        if (prop == null) return;



                        if (prop.type == TPropEditType.PETenum)
                        {
                            prop.value = comboBoxPropsEnumSearch.SelectedIndex.ToString();
                            prop.ownNode.Text = prop.Name + ": " + prop.ShowValue();

                        }

                        if (prop.type == TPropEditType.PETbool)
                        {
                            prop.value = comboBoxPropsEnumSearch.SelectedIndex.ToString();
                            prop.ownNode.Text = prop.Name + ": " + prop.ShowValue();

                        }
                    }

                }
            }
            else
            {
                ConsoleEx.WriteLineRed("Node is null");
            }
        }

        private void textBoxSearchVobs_TextChanged(object sender, EventArgs e)
        {
            TreeNode node = treeViewSearchClass.SelectedNode;
            TextBox textBox = sender as TextBox;
            int index = 0;

            if (node != null && node.Tag.ToString() != Constants.TAG_FOLDER)
            {
                int.TryParse(node.Tag.ToString(), out index);

                if (index >= 0)
                {


                    //Console.WriteLine("Change entry with index: " + index);
                    CProperty prop = null;

                    if (radioButtonConvertOld.Checked)
                    {
                        if (index < searchProps.Count) prop = searchProps[index];
                    }
                    else
                    {
                        if (index < newProps.Count) prop = newProps[index];
                    }

                    if (prop == null) return;

                    /*
                    if (prop.backup_value == textBox.Text.Trim())
                    {
                        buttonApply.Enabled = false;
                        buttonRestore.Enabled = false;
                        return;
                    }
                    */


                    if (prop.type == TPropEditType.PETint || prop.type == TPropEditType.PETfloat)
                    {
                        if (radioButtonSearchLessThan.Checked)
                        {
                            prop.numSearchType = TSearchNumberType.TS_LESSTHAN;
                        }
                        else if (radioButtonSearchBiggerThan.Checked)
                        {
                            prop.numSearchType = TSearchNumberType.TS_MORETHAN;
                        }
                        else if (radioButtonSearchEquals.Checked)
                        {
                            prop.numSearchType = TSearchNumberType.TS_EQUALS;
                        }

                        
                    }

                    prop.moreThanZero = checkBoxMoreThanZero.Checked;

                    prop.value = textBox.Text.Trim().ToUpper();
                    node.Text = prop.Name + ": " + prop.ShowValue();
                }
            }
            else
            {
                ConsoleEx.WriteLineGreen("Textbox change with null node");
            }
        }

        private void textBoxSearchVobs_KeyPress(object sender, KeyPressEventArgs e)
        {

            if (currentFieldtype == TPropEditType.PETint)
            {
                if (!char.IsControl(e.KeyChar) && !Utils.IsNumberInput(e.KeyChar, false, true))
                {
                    e.Handled = true;
                }
            }
            else if (currentFieldtype == TPropEditType.PETfloat)
            {
                if (!char.IsControl(e.KeyChar) && !Utils.IsNumberInput(e.KeyChar, true, true))
                {
                    e.Handled = true;
                }

                // only allow one decimal point
                if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
                {
                    e.Handled = true;
                }
            }

            if (e.KeyChar == (char)13)
            {
                e.Handled = true;
                button9_Click(null, null);
            }
        }

        private void textBoxVecSearch0_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) &&
         (e.KeyChar != '.') && (e.KeyChar != '-'))
            {
                e.Handled = true;
            }

            // only allow one decimal point
            if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
            {
                e.Handled = true;
            }
        }


        private void ChangeVecDataTextBox(object sender, EventArgs e)
        {
            TreeNode node = treeViewSearchClass.SelectedNode;
            TextBox textBox = sender as TextBox;
            int index = 0;


            if (node != null && node.Tag.ToString() != Constants.TAG_FOLDER)
            {
                int.TryParse(node.Tag.ToString(), out index);

                if (index >= 0)
                {

                    //Console.WriteLine("Change entry with index: " + index);
                    CProperty prop = null;

                    if (radioButtonConvertOld.Checked)
                    {
                        if (index < searchProps.Count) prop = searchProps[index];
                    }
                    else
                    {
                        if (index < newProps.Count) prop = newProps[index];
                    }

                    if (prop == null) return;

                    prop.value = textBoxVecSearch0.Text.Trim() + " " + textBoxVecSearch1.Text.Trim() + " " + textBoxVecSearch2.Text.Trim();


                    node.Text = prop.Name + ": " + prop.ShowValue();

                }
            }
            else
            {
                ConsoleEx.WriteLineGreen("Textbox change with null node");
            }
        }


        private void textBoxVecSearch0_TextChanged(object sender, EventArgs e)
        {
            ChangeVecDataTextBox(sender, e);
        }

        private void button9_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            bool checkValueFound = false;

            bool debug = false; // debug output to console

            if (comboBoxSearchType.SelectedItem == null)
            {
                return;
            }

            onlyNameVisualSearch = 0;
            int countSelected = 0;

            string searchName = "";

            SpaceFastVobFieldsSearch fastSearchType = SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_NONE;

            Imports.Extern_PrepareSearchEntry(Convert.ToInt32(checkBoxSearchUseRegex.Checked));

            for (int i = 0; i < searchProps.Count; i++)
            {
                var curProp = searchProps[i];

                if (curProp.selectedForSearch)
                {
                    checkValueFound = true;
                    countSelected++;

                    // vobName, TPropEditType, value (string)
                    Imports.Stack_PushString(curProp.Name);
                    Imports.Stack_PushString(curProp.GroupName);
                    Imports.Stack_PushInt((int)curProp.type);
                    Imports.Stack_PushString(curProp.value);
                    Imports.Stack_PushInt((int)curProp.numSearchType);
                    Imports.Stack_PushInt(Convert.ToInt32(curProp.moreThanZero));
                    Imports.Extern_AddSearchEntry();

                    if (curProp.GroupName == "Vob")
                    {
                        if (curProp.Name == "vobName")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_NAME;
                            searchName = searchProps[i].value;
                        }
                        else if (curProp.Name == "visual")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_VISUAL;
                        }
                        else if (curProp.Name == "showVisual")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_SHOW_VISUAL;
                        }
                        else if (curProp.Name == "cdDyn")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_CD_DYNYAMIC;
                        }
                        else if (curProp.Name == "cdStatic")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_CD_STATIC;
                        }
                        else if (curProp.Name == "staticVob")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_STATIC_VOB;
                        }
                        else if (curProp.Name == "visualAniMode")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_ANI_MODE;
                        }
                        else if (curProp.Name == "visualAniModeStrength")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_ANI_MODE_STR;
                        }
                        else if (curProp.Name == "vobFarClipZScale")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_FAR_CLIP_ZSCALE;
                        }
                        else if (curProp.Name == "visualCamAlign")
                        {
                            fastSearchType |= SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_VISUAL_CAM_ALIGN;
                        }
                    }
                    

                    if (curProp.type == TPropEditType.PETstring && checkBoxSearchUseRegex.Checked)
                    {

                        Regex regEx = null;

                        try
                        {
                            regEx = new Regex(@curProp.value, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                        }
                        catch (ArgumentException)
                        {
                            MessageBox.Show(Localizator.Get("BAD_REGEX"));
                            return;
                        }

                    }
                }
            }

            // if we found ANY selected field which CAN'T be checked in a fast way => no fast search AT ALL
            if (countSelected != Utils.GetIntMaskCountTrue(Convert.ToInt32(fastSearchType)))
            {
                fastSearchType = SpaceFastVobFieldsSearch.FAST_SEARCH_FIELD_NONE;
            }

            //ConsoleEx.WriteLineRed(countSelected + " " + isNameSelected + " " + isVisualSelected);


            if (!checkValueFound)
            {
                //MessageBox.Show(Localizator.Get("SET_ANY_FIELD_SEARCH"));
                //return;
            }


            if (comboBoxSearchType.SelectedIndex == 2 && replaceZenPath.Length == 0)
            {
                MessageBox.Show(Localizator.Get("NO_REPLACE_VOBTREE"));
                return;
            }

            // "Old" radio in convert mode = plain search: skip the conversion
            // validations (target class / forbidden source) entirely
            if (comboBoxSearchType.SelectedIndex == 1 && !radioButtonConvertOld.Checked)
            {
                string targetClass = comboBoxSearchClassReplace.Text;

                int bracketPos = targetClass.IndexOf('[');

                if (bracketPos >= 0)
                {
                    targetClass = targetClass.Substring(0, bracketPos);
                }

                targetClass = targetClass.Replace(".", "").Trim();

                if (targetClass.Length == 0)
                {
                    MessageBox.Show(Localizator.Get("NO_CONVERT_TARGET_CLASS"));
                    return;
                }

                // source class forbidden for conversion (zCZone, waypoints,
                // lights, ...): the engine would skip all such vobs anyway
                string sourceClass = comboBoxSearchClass.Text.Replace(".", "").Trim();

                if (IsConvertForbiddenClass(sourceClass))
                {
                    MessageBox.Show(Localizator.Get("CONVERT_FORBIDDEN_SOURCE_CLASS"));
                    return;
                }

                convertLogCount = 0;
                if (debug) ConsoleEx.WriteLineGreen("[CONVERT] button9: target class='" + targetClass + "'");
            }

            // "Old" radio in convert mode = full copy of the plain search:
            // no confirmation, exactly like modes 0/5
            bool plainSearchConfirm = comboBoxSearchType.SelectedIndex == 0
                || comboBoxSearchType.SelectedIndex == 5
                || (comboBoxSearchType.SelectedIndex == 1 && radioButtonConvertOld.Checked);

            if (!plainSearchConfirm)
            {
                DialogResult res = MessageBox.Show(Localizator.Get("askSure"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

                if (res != DialogResult.OK)
                {
                    return;
                }
            }


            int collectRadius = -1;
            // check radius
            if (checkBoxSearchInRadius.Checked)
            {
                var text = textBoxInRadius.Text.Trim();

                if (text.Length > 0)
                {
                    collectRadius = int.Parse(textBoxInRadius.Text.Trim());

                    if (collectRadius == 0)
                    {
                        collectRadius = -1;
                    }
                }

            }


            OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_START"));

            Stopwatch s = new Stopwatch();
            s.Start();

            listBoxSearchResult.Items.Clear();
            searchResultVobsNamesTemp.Clear();
            searchResultVobsAddr.Clear();






            //ConsoleEx.WriteLineYellow(searchName);


            Imports.Stack_PushString(searchName);
            Imports.Stack_PushString(replaceZenPath);
            Imports.Extern_SetSearchVobName();


            Imports.Stack_PushInt(countSelected);
            Imports.Stack_PushInt(Convert.ToInt32(checkBoxSearchItem.Checked));
            Imports.Stack_PushInt(Convert.ToInt32(checkBoxMatchNames.Checked));
            Imports.Stack_PushInt(collectRadius);

            if (debug) ConsoleEx.WriteLineGreen("[CONVERT] button9: mode=" + comboBoxSearchType.SelectedIndex + " countSelected=" + countSelected);

            // "Old" radio in convert mode = plain search: run the engine search
            // path (type 0) so the result list is filled exactly like mode 0
            // (the engine only pushes found vobs to the list for type Search)
            int engineSearchType = (comboBoxSearchType.SelectedIndex == 1 && radioButtonConvertOld.Checked)
                ? 0 : comboBoxSearchType.SelectedIndex;

            int result = Imports.Extern_SearchVobs(checkBoxSearchDerived.Checked,
                checkBoxSearchHasChildren.Checked, engineSearchType, Convert.ToInt32(fastSearchType));

            if (debug) ConsoleEx.WriteLineGreen("[CONVERT] button9: engine result=" + result);


            s.Stop();



            string timeSpend = string.Format("{0:HH:mm:ss.fff}", new DateTime(s.Elapsed.Ticks));


            if (comboBoxSearchType.SelectedIndex == 0 || comboBoxSearchType.SelectedIndex == 5)
            {
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": " + listBoxSearchResult.Items.Count;
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_STOP") + result.ToString() + " (" + timeSpend + ")");
            }

            if (comboBoxSearchType.SelectedIndex == 1 && radioButtonConvertOld.Checked)
            {
                // "Old" radio = plain search: report like mode 0 (found count)
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": " + listBoxSearchResult.Items.Count;
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_STOP") + listBoxSearchResult.Items.Count + " (" + timeSpend + ")");
            }
            else if (comboBoxSearchType.SelectedIndex == 1)
            {
                // the "vobs to process" count is printed by the engine before the
                // conversion starts (OnConvertVobsCount callback)
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": ";
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_CONVERT") + result.ToString() + " (" + timeSpend + ")");
            }


            if (comboBoxSearchType.SelectedIndex == 2)
            {
                //labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": " + listBoxSearchResult.Items.Count;
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": ";
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_REPLACEZEN") + result.ToString() + " (" + timeSpend + ")");
            }

            if (comboBoxSearchType.SelectedIndex == 3)
            {
                //labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": " + listBoxSearchResult.Items.Count;
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": ";
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_REMOVEVOBS") + result.ToString() + " (" + timeSpend + ")");
            }





            if (comboBoxSearchType.SelectedIndex == 4)
            {
                //labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": " + listBoxSearchResult.Items.Count;
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": ";
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_DYNCOLL_VOBS") + result.ToString() + " (" + timeSpend + ")");
            }

            if (comboBoxSearchType.SelectedIndex == 6)
            {
                labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": ";
                OrbisNeu.form.AddText(Localizator.Get("VOB_SEARCH_RENAME_VOBS") + result.ToString() + " (" + timeSpend + ")");
            }

        }

        private void button8_Click(object sender, EventArgs e)
        {
            labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ": ";
            listBoxSearchResult.Items.Clear();
            searchResultVobsAddr.Clear();
            textBoxSearchVobs.Text = "";

            for (int i = 0; i < searchProps.Count; i++)
            {
                searchProps[i].selectedForSearch = false;
                searchProps[i].value = searchProps[i].backup_value;
                searchProps[i].ownNode.SelectedImageIndex = 5;
                searchProps[i].ownNode.ImageIndex = 5;
                searchProps[i].ownNode.Text = searchProps[i].Name + ": " + searchProps[i].ShowValue();
            }
        }


        [DllExport]
        public static void AddSearchVobResult(uint addr)
        {
            /*
            if (searchResultVobsAddr.Contains(addr))
            {
                return;
            }
            */
            //OrbisNeu.objectsWin.listBoxSearchResult.Items.Add(Imports.Stack_PeekString());
            searchResultVobsNamesTemp.Add(Imports.Stack_PeekString());
            searchResultVobsAddr.Add(addr);
        }

        [DllExport]
        public static void OnSearchResultEnd()
        {
            OrbisNeu.objectsWin.listBoxSearchResult.Items.AddRange(searchResultVobsNamesTemp.ToArray());

            searchResultVobsNamesTemp.Clear();
        }

        [DllExport]
        public static void OnConvertVobsCount()
        {
            // the engine reports the found count right before the conversion
            // starts: print it so the user sees the scale before the edits
            int count = Imports.Stack_PeekInt();
            OrbisNeu.form.AddText(Localizator.Get("CONVERT_VOBS_TO_PROCESS") + count);
        }

        [DllExport]
        public static void OnConvertMode()
        {
            // the engine flags the conversion loop (1 = start, 0 = end): while
            // set, AddInfoUserAction suppresses per-vob log messages if the
            // "Ignore messages during conversion" option is ON
            ObjTree.convertInProgress = Imports.Stack_PeekInt() != 0;
        }

        [DllExport]
        public static bool ConvertVobs()
        {
            string vobInfo = Imports.Stack_PeekString();

            bool debug = false; // debug output to console
            bool dbg = debug && convertLogCount < 3;
            convertLogCount++;

            if (dbg)
                ConsoleEx.WriteLineGreen("[CONVERT] ConvertVobs: vobInfo.len=" + vobInfo.Length);

            convertProps.Clear();
            foldersConvertVob.Clear();
            currentFolderNameConvertVob = "";


            //static Dictionary<string, FolderEntry> foldersConvertVob = new Dictionary<string, FolderEntry>();
            //static string currentFolderNameConvertVob = "";

            bool useRegx = OrbisNeu.objectsWin.checkBoxSearchUseRegex.Checked;

            string[] words = vobInfo.Replace("\t", "").Split('\n');

            List<string> rawProps = new List<string>();

            for (int i = 0; i < words.Length; i++)
            {
                words[i] = words[i].Trim();
                rawProps.Add(words[i]);

                if (words[i].Length == 0 || words[i].Contains('[') || (!words[i].Contains(':') || !words[i].Contains('=')))
                {
                    continue;
                }

                

                if (words[i].Contains("groupBegin"))
                {
                    string folderName = words[i].Substring(0, words[i].IndexOf('='));

                    FolderEntry f = new FolderEntry();
                    f.parent = currentFolderNameConvertVob;

                    foldersConvertVob.Add(folderName, f);
                    currentFolderNameConvertVob = folderName;
                    continue;
                }

                if (words[i].Contains("groupEnd"))
                {
                    currentFolderNameConvertVob = foldersConvertVob[currentFolderNameConvertVob].parent;
                    continue;
                }

                CProperty prop = new CProperty();
                prop.Name = words[i].Substring(0, words[i].IndexOf('='));
                prop.GroupName = currentFolderNameConvertVob;

                int pos = words[i].IndexOf('=');
                int pos2 = words[i].IndexOf(':');

                prop.SetType(words[i].Substring(pos + 1, pos2 - pos - 1));

                pos = words[i].IndexOf(':');

                prop.SetValue(words[i].Substring(pos + 1, words[i].Length - pos - 1));

                if (currentFolderNameConvertVob != "")
                {
                    prop.node = foldersConvertVob[currentFolderNameConvertVob].node;
                }

                convertProps.Add(prop);
            }



            for (int i = 0; i < newProps.Count; i++)
                if (newProps[i].selectedForSearch)
                {
                    bool found = false;
                    int pc = 0;
                    while (!found && pc < convertProps.Count)
                    {
                        found = convertProps[pc].Name == newProps[i].Name;
                        if (!found) pc++;
                    }

                    if (found)
                    {
                        convertProps[pc] = newProps[i];
                    }
                }

            // final dump: original lines with applied overrides
            string[] raw = vobInfo.Replace("\t", "").Split('\n');

            for (int j = 0; j < raw.Length; j++)
            {
                if (raw[j].Length == 0)
                {
                    continue;
                }

                for (int i = 0; i < convertProps.Count; i++)
                {
                    if (Regex.IsMatch(raw[j], "^" + convertProps[i].Name + @"=\w", RegexOptions.IgnoreCase))
                    {
                        string baseStr = raw[j].Substring(0, raw[j].IndexOf(':') + 1) + convertProps[i].value;
                        //Console.WriteLine(baseStr);
                        raw[j] = baseStr;
                    }
                }

            }


            StringBuilder str = new StringBuilder();

            for (int j = 0; j < raw.Length; j++)
            {
                str.Append(raw[j] + "\n");
            }

            // "New"-marked fields missing from the old vob dump: append them
            // as lines to the final dump - the engine applies them by name to the
            // target class structure (e.g. focusName exists in oCMOB but not in zCVob)
            int addedCount = 0;

            for (int i = 0; i < newProps.Count; i++)
            {
                if (!newProps[i].selectedForSearch) continue;

                bool found = false;

                for (int pc = 0; pc < convertProps.Count; pc++)
                {
                    if (convertProps[pc].Name == newProps[i].Name)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    str.Append(newProps[i].Name + "=" + newProps[i].GetNameType() + ":"
                        + newProps[i].value + "\n");
                    addedCount++;
                }
            }

            if (dbg)
            {
                int newSelected = 0;
                for (int i = 0; i < newProps.Count; i++)
                    if (newProps[i].selectedForSearch) newSelected++;

                ConsoleEx.WriteLineGreen("[CONVERT] ConvertVobs: words=" + words.Length
                    + " newProps=" + newProps.Count + " newSelected=" + newSelected
                    + " convertProps=" + convertProps.Count + " added=" + addedCount
                    + " result.len=" + str.Length);
            }

            Imports.Stack_PushString(str.ToString());
            Imports.Extern_AddConvertVob();

            return true;

        }


        [DllExport]
        public static bool CompareByNameOrVisual()
        {
            bool match = false;
            bool useRegx = OrbisNeu.objectsWin.checkBoxSearchUseRegex.Checked;
            string visualName = Imports.Stack_PeekString();
            string vobName = Imports.Stack_PeekString();

            bool flagSearchName = OrbisNeu.objectsWin.onlyNameVisualSearch == 1;
            bool flagSearchVisual = OrbisNeu.objectsWin.onlyNameVisualSearch == 2;

            compareProps.Clear();
            foldersCompare.Clear();
            currentFolderNameCompare = "";

            //ConsoleEx.WriteLineGreen(vobName + "; " + visualName + " SearchPropsCount: " + searchProps.Count);

            int j = 0;
            while (j < searchProps.Count)
            {
                if (flagSearchName && searchProps[j].selectedForSearch && searchProps[j].Name == "vobName")
                {
                    if (useRegx)
                    {
                        Regex reg = new Regex(searchProps[j].value, RegexOptions.IgnoreCase);

                        match = reg.IsMatch(vobName);
                    }
                    else
                    {
                        match = vobName == searchProps[j].value;
                    }

                    return match;
                }
                else if (flagSearchVisual && searchProps[j].selectedForSearch && searchProps[j].Name == "visual")
                {
                    if (useRegx)
                    {
                        Regex reg = new Regex(searchProps[j].value, RegexOptions.IgnoreCase);

                        match = reg.IsMatch(visualName);
                    }
                    else
                    {
                        match = visualName == searchProps[j].value;
                    }

                    return match;
                }
                j++;
            }

            return false;
        }

        [DllExport]
        public static bool CompareVobs()
        {
            string vobInfo = Imports.Stack_PeekString();

            compareProps.Clear();
            foldersCompare.Clear();
            currentFolderNameCompare = "";

            //ConsoleEx.WriteLineRed("");

            bool useRegx = OrbisNeu.objectsWin.checkBoxSearchUseRegex.Checked;


            string[] words = vobInfo.Replace("\t", "").Split('\n');

            for (int i = 0; i < words.Length; i++)
            {
                words[i] = words[i].Trim();

                if (words[i].Length == 0 || words[i].Contains('[') || (!words[i].Contains(':') || !words[i].Contains('=')))
                {
                    continue;
                }

                if (words[i].Contains("groupBegin"))
                {
                    string folderName = words[i].Substring(0, words[i].IndexOf('='));

                    FolderEntry f = new FolderEntry();
                    f.parent = currentFolderNameCompare;

                    foldersCompare.Add(folderName, f);
                    currentFolderNameCompare = folderName;
                    continue;
                }

                if (words[i].Contains("groupEnd"))
                {
                    currentFolderNameCompare = foldersCompare[currentFolderNameCompare].parent;
                    continue;
                }

                CProperty prop = new CProperty();
                prop.Name = words[i].Substring(0, words[i].IndexOf('='));
                prop.GroupName = currentFolderNameCompare;

                int pos = words[i].IndexOf('=');
                int pos2 = words[i].IndexOf(':');

                prop.SetType(words[i].Substring(pos + 1, pos2 - pos - 1));

                pos = words[i].IndexOf(':');

                prop.SetValue(words[i].Substring(pos + 1, words[i].Length - pos - 1));

                if (currentFolderNameCompare != "")
                {
                    prop.node = foldersCompare[currentFolderNameCompare].node;
                }

                compareProps.Add(prop);
            }

            //ConsoleEx.WriteLineRed(compareProps.Count.ToString());

            bool match = true;
            int j = 0;
            while (match && j < searchProps.Count)
            {
                if (searchProps[j].selectedForSearch)
                {
                    match = false;
                    int pc = 0;

                    while (!match && pc < compareProps.Count)
                    {
                        if (compareProps[pc].Name == searchProps[j].Name)
                        {
                            //ConsoleEx.WriteLineRed(compareProps[pc].Name + ": " + compareProps[pc].value + "/" + searchProps[j].value);
                            // compare is the vob we are looking at, search is what the interface holds

                            if (compareProps[pc].type == TPropEditType.PETint || compareProps[pc].type == TPropEditType.PETfloat)
                            {

                                match = compareProps[pc].value == searchProps[j].value;

                                // if the strings (numbers) are not equal, then
                                if (!match 
                                    && searchProps[j].numSearchType != TSearchNumberType.TS_EQUALS
                                    && searchProps[j].value != ""
                                    && compareProps[pc].value != ""
                                   )
                                {
                                    if (compareProps[pc].type == TPropEditType.PETint)
                                    {
                                       // ConsoleEx.WriteLineRed("INT");
                                        int vobIntValue = Convert.ToInt32(compareProps[pc].value);
                                        int searchIntValue = Convert.ToInt32(searchProps[j].value);

                                        
                                        if (searchProps[j].numSearchType == TSearchNumberType.TS_LESSTHAN)
                                        {
                                            match = vobIntValue <= searchIntValue;

                                            // check > 0
                                            if (match && searchProps[j].moreThanZero)
                                            {
                                                match = vobIntValue > 0;
                                            }
                                        }
                                        else if (searchProps[j].numSearchType == TSearchNumberType.TS_MORETHAN)
                                        {
                                            match = vobIntValue >= searchIntValue;

                                            // check > 0
                                            if (match && searchProps[j].moreThanZero)
                                            {
                                                match = vobIntValue > 0;
                                            }
                                        }
                                    }
                                    else if (compareProps[pc].type == TPropEditType.PETfloat)
                                    {
                                        //ConsoleEx.WriteLineRed("FLOAT");

                                        double vobFloatValue = 0;
                                        double searchFloatValue = 0;

                                        if (Double.TryParse(searchProps[j].value, NumberStyles.Any, CultureInfo.InvariantCulture, out searchFloatValue) 
                                            && Double.TryParse(compareProps[pc].value, NumberStyles.Any, CultureInfo.InvariantCulture, out vobFloatValue)
                                            )
                                        {
                                           // ConsoleEx.WriteLineGreen("TryParse ok");

                                            float valCompare = Convert.ToSingle(searchFloatValue, CultureInfo.InvariantCulture);
                                            float valVob = Convert.ToSingle(vobFloatValue, CultureInfo.InvariantCulture);


                                            if (searchProps[j].numSearchType == TSearchNumberType.TS_LESSTHAN)
                                            {
                                                match = valVob <= valCompare;
                                                // check > 0
                                                if (match && searchProps[j].moreThanZero)
                                                {
                                                    match = valVob > 0;
                                                }
                                            }
                                            else if (searchProps[j].numSearchType == TSearchNumberType.TS_MORETHAN)
                                            {
                                                match = valVob >= valCompare;
                                                // check > 0
                                                if (match && searchProps[j].moreThanZero)
                                                {
                                                    match = valVob > 0;
                                                }
                                            }
                                        }

                                        
                                    }
                                }

                            }
                            else if (useRegx)
                            {
                                Regex reg = new Regex(searchProps[j].value, RegexOptions.IgnoreCase);

                                match = reg.IsMatch(compareProps[pc].value);
                            }
                            else
                            {
                                match = compareProps[pc].value == searchProps[j].value;
                            }
                            
                            
                            
                        }
                        if (!match) pc++;
                    }

                }
                ++j;
            }

            return match;

        }

        private void listBoxSearchResult_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index = listBoxSearchResult.IndexFromPoint(e.Location);

            if (index != System.Windows.Forms.ListBox.NoMatches)
            {
                if (listBoxSearchResult.Items.Count >= index - 1)
                {
                    uint vobAddr = searchResultVobsAddr[index];
                    //ConsoleEx.WriteLineGreen(vobAddr + " index " + index);

                    try
                    {
                        OrbisNeu.objTreeWin.globalTree.SelectedNode =
                        ObjTree.globalEntries[vobAddr].node;
                    }
                    catch
                    {
                        ConsoleEx.WriteLineGreen("listBoxSearchResult_MouseDoubleClick. Can't find vob with addr: " + Utils.ToHex(vobAddr));
                    }
                    selectTabBlocked = 2;
                    Imports.Extern_SelectVob(vobAddr);


                }

            }
        }

        private void listBoxSearchResult_MouseClick(object sender, MouseEventArgs e)
        {
            int index = listBoxSearchResult.IndexFromPoint(e.Location);

            if (index != System.Windows.Forms.ListBox.NoMatches)
            {
                if (listBoxSearchResult.Items.Count >= index - 1)
                {
                    uint vobAddr = searchResultVobsAddr[index];
                    //ConsoleEx.WriteLineGreen(vobAddr + " index " + index);

                    try
                    {
                        OrbisNeu.objTreeWin.globalTree.SelectedNode =
                        ObjTree.globalEntries[vobAddr].node;

                        selectTabBlocked = 2;
                        Imports.Extern_SelectVobSync(vobAddr);
                    }
                    catch
                    {
                        ConsoleEx.WriteLineGreen("vobListSelect. Can't find vob with addr: " + Utils.ToHex(vobAddr));
                    }


                }

            }
        }

        private void comboBoxSearchType_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox cb = sender as ComboBox;

            bool debug = false; // debug output to console
            if (debug) ConsoleEx.WriteLineGreen("[CONVERT] mode switch: index=" + cb.SelectedIndex
                + " old=" + radioButtonConvertOld.Checked + " new=" + radioButtonConvertNew.Checked);

            comboBoxSearchClassReplace.Visible = false;
            radioButtonConvertOld.Visible = false;
            radioButtonConvertNew.Visible = false;
            textBoxRenameVob.Visible = false;
            labelRenameVob.Visible = false;
            checkBoxAutoNumerate.Visible = false;

            // in search mode the radio must be on "Old": after "New" from conversion
            // mode search/handlers read newProps -> search stops working.
            // reset radio + restore search class tree (clean=true path)
            if (cb.SelectedIndex == 0)
            {
                dontUpdateConvertRadio = true;
                radioButtonConvertOld.Checked = true;
                comboBoxSearchClass_SelectedIndexChanged(comboBoxSearchClass, null);
                dontUpdateConvertRadio = false;
            }

            switch (cb.SelectedIndex)
            {
                case 0: buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE0"); break;
                case 1: UpdateConvertButtonCaption(); break;
                case 2: buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE2"); break;
                case 3: buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE3"); break;
                case 4: buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE_DYNAMIC"); break;
                case 5: buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE0"); break;
                case 6: buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE_RENAME"); break;

                 
            }

            //rename
            if (cb.SelectedIndex == 6)
            {
                if (renameWin == null)
                {
                    renameWin = new RenameForm();
                }

                renameWin.ShowDialog(this);
            }

            if (cb.SelectedIndex == 1)
            {
                comboBoxSearchClassReplace.Visible = true;
                radioButtonConvertOld.Visible = true;
                radioButtonConvertNew.Visible = true;
            }
            else if (radioButtonConvertNew.Checked)
            {

                treeViewSearchClass.Nodes.Clear();

                string selectedClass = comboBoxSearchClass.Text.Replace(".", "").Trim();

                if (selectedClass.Length == 0)
                {
                    // empty class: do not call the engine (empty class resets search state)
                    FillClassFieldsConvert("");
                }
                else
                {
                    Imports.Stack_PushString(selectedClass);
                    Imports.Extern_GetClassFields(true);

                    string result = Imports.Stack_PeekString();

                    FillClassFields(result);

                    comboBoxSearchClassReplace_SelectedIndexChanged(comboBoxSearchClassReplace, null);
                }
            }



            if (cb.SelectedIndex == 2)
            {
                OpenFileDialog openFileDialogVobTree = new OpenFileDialog();

                openFileDialogVobTree.Filter = Constants.FILE_FILTER_OPEN_VOBTREE;

                Imports.Stack_PushString("treeVobPath");
                Imports.Extern_GetSettingStr();
                string path = Imports.Stack_PeekString();

                openFileDialogVobTree.InitialDirectory = Utils.GetInitialDirectory(path);

                openFileDialogVobTree.RestoreDirectory = true;

                if (openFileDialogVobTree.ShowDialog(this) == DialogResult.OK)
                {
                    replaceZenPath = openFileDialogVobTree.FileName.Trim();
                }

            }
            /*
            if (cb.SelectedIndex == 4)
            {

                checkBoxAutoNumerate.Visible = true;
                textBoxRenameVob.Visible = true;
                labelRenameVob.Visible = true;
                labelRenameVob.Text = Localizator.Get("labelRenameVob");
                checkBoxAutoNumerate.Text = Localizator.Get("checkBoxAutoNumerate");
                
                textBoxRenameVob.Text = String.Empty;
            }
            */
            //dynamic
            if (cb.SelectedIndex == 4)
            {
                
            }
        }


        // the search/convert button caption follows the convert radio:
        // "Old" = plain search, "New" = conversion of the found vobs
        private void UpdateConvertButtonCaption()
        {
            if (comboBoxSearchType.SelectedIndex == 1)
            {
                buttonSearchVobsDo.Text = radioButtonConvertNew.Checked
                    ? Localizator.Get("VOB_SEARCH_TYPE1")
                    : Localizator.Get("VOB_SEARCH_TYPE0");
            }
        }

        private void radioButtonConvertNew_CheckedChanged(object sender, EventArgs e)
        {
            if (dontUpdateConvertRadio) return;

            RadioButton rb = sender as RadioButton;

            if (rb.Checked)
            {
                UpdateConvertButtonCaption();

                // the combo may be empty (source class never changed since init):
                // fill it so the target class is always available
                if (comboBoxSearchClassReplace.Items.Count == 0)
                    FillConvertTargetCombo();

                treeViewSearchClass.Nodes.Clear();


                string selectedClass = comboBoxSearchClassReplace.Text.Replace(".", "").Trim();
                // ConsoleEx.WriteLineRed(selectedClass);

                bool debug = false; // debug output to console
                if (debug) ConsoleEx.WriteLineGreen("[CONVERT] radio New: target='" + selectedClass + "'");

                if (selectedClass.Length == 0)
                {
                    // empty target class: do not call the engine (empty class resets
                    // search state), only clear newProps
                    FillClassFieldsConvert("");
                    return;
                }

                Imports.Stack_PushString(selectedClass);
                Imports.Extern_GetClassFields(true);

                string result = Imports.Stack_PeekString();

                FillClassFieldsConvert(result, false);


            }
        }

        private void radioButtonConvertOld_CheckedChanged(object sender, EventArgs e)
        {
            if (dontUpdateConvertRadio) return;

            RadioButton rb = sender as RadioButton;

            if (rb.Checked)
            {
                // "Old" = plain search: drop the conversion target set by "New"
                Imports.Extern_ClearConvertTarget();

                UpdateConvertButtonCaption();

                treeViewSearchClass.Nodes.Clear();


                string selectedClass = comboBoxSearchClass.Text.Replace(".", "").Trim();

                bool debug = false; // debug output to console
                if (debug) ConsoleEx.WriteLineGreen("[CONVERT] radio Old: source='" + selectedClass + "'");

                if (selectedClass.Length == 0)
                {
                    FillClassFields("", false);
                    return;
                }

                Imports.Stack_PushString(selectedClass);
                Imports.Extern_GetClassFields(false);

                string result = Imports.Stack_PeekString();

                FillClassFields(result, false);
            }
        }

        private void comboBoxSearchClassReplace_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox cb = sender as ComboBox;

            if (dontUpdateConvertTargetCombo) return;

            if (!OrbisNeu.isInit)
            {
                return;
            }

            string selectedClass = cb.Text.Replace(".", "").Trim();

            bool debug = false; // debug output to console
            if (debug) ConsoleEx.WriteLineGreen("[CONVERT] replace combo: target='" + selectedClass + "'");

            if (selectedClass.Length == 0)
            {
                FillClassFieldsConvert("");
                return;
            }

            Imports.Stack_PushString(selectedClass);
            Imports.Extern_GetClassFields(true);

            string result = Imports.Stack_PeekString();


            FillClassFieldsConvert(result);

            radioButtonConvertNew.Checked = true;
        }

        private void radioButtonSearchEquals_CheckedChanged(object sender, EventArgs e)
        {
            if (dontUpdateNumType || Imports.Extern_IsWorldLoaded() == 0) return;

            textBoxSearchVobs_TextChanged(textBoxSearchVobs, null);
        }

        private void listBoxSearchResult_MouseDown(object sender, MouseEventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (e.Button == MouseButtons.Middle)
            {

                int index = lb.IndexFromPoint(e.Location);
                {
                    if (index >= 0 && lb.Items.Count > 0)
                    {
                        string name = lb.GetItemText(lb.Items[index]);


                        string text = name;
                        int indexMiddle = text.LastIndexOf('(');

                        text = text.Substring(0, indexMiddle - 1);
                        text = text.Trim();

                        Utils.SetCopyText(text);
                    }
                }
            }
        }

        private void groupBoxSearchClasses_Enter(object sender, EventArgs e)
        {

        }

        private void checkBoxSearchItem_CheckedChanged(object sender, EventArgs e)
        {
            var box = sender as CheckBox;

            
            if (checkBoxSearchHasChildren.Checked && box.Checked)
            {
                checkBoxSearchHasChildren.Checked = false;
            }

            if (checkBoxMatchNames.Checked && box.Checked)
            {
                checkBoxMatchNames.Checked = false;
            }
            
        }

        private void checkBoxSearchHasChildren_CheckedChanged(object sender, EventArgs e)
        {
            var box = sender as CheckBox;


            if (checkBoxSearchItem.Checked && box.Checked)
            {
                checkBoxSearchItem.Checked = false;
            }

            if (checkBoxMatchNames.Checked && box.Checked)
            {
                checkBoxMatchNames.Checked = false;
            }
        }

        private void checkBoxMatchNames_CheckedChanged(object sender, EventArgs e)
        {
            var box = sender as CheckBox;


            if (checkBoxSearchItem.Checked && box.Checked)
            {
                checkBoxSearchItem.Checked = false;
            }

            if (checkBoxSearchHasChildren.Checked && box.Checked)
            {
                checkBoxSearchHasChildren.Checked = false;
            }
        }

        private void textBoxInRadius_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!Utils.IsNumberInput(e.KeyChar, false, false) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void checkBoxSearchInRadius_CheckedChanged(object sender, EventArgs e)
        {
            textBoxInRadius.Enabled = checkBoxSearchInRadius.Checked;
        }

        private void checkBoxMoreThanZero_CheckedChanged(object sender, EventArgs e)
        {
            if (dontUpdateNumType || Imports.Extern_IsWorldLoaded() == 0) return;

            textBoxSearchVobs_TextChanged(textBoxSearchVobs, null);
        }
    }
}
