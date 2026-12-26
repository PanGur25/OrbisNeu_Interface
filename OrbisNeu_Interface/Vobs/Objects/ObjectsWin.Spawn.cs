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
    // The tab with groups of NPC
    public partial class ObjectsWin
    {
        public Dictionary<string, List<string>> spawnListData;

        private void buttonSpawnClear_Click(object sender, EventArgs e)
        {
            Imports.Extern_Spawn_ClearList();
        }

        private void buttonSpawnDo_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (listBoxLocations.SelectedItem == null)
            {
                MessageBox.Show(Localizator.Get("WIN_SPAWN_NO_GROUP_SELECTED"));
                return;
            }

            if (!OrbisNeu.form.toolStripButtonHelpVobs.Checked)
            {
                MessageBox.Show(Localizator.Get("WIN_SPAWN_NO_HELP_VOBS"));
                return;
            }

            Imports.Extern_Spawn_ClearList();

            Imports.Extern_Spawn_ClearFuncList();

            foreach (var item in listBoxFuncs.Items)
            {
                Imports.Stack_PushString(item.ToString());
                Imports.Extern_Spawn_AddInList();
            }
 

            Imports.Extern_Spawn_Collect();
        }

        private void buttonLocationSpawnNew_Click(object sender, EventArgs e)
        {
            formConf.buttonConfirmNo.Text = Localizator.Get("WIN_COMPLIGHT_CLOSEBUTTON");
            formConf.buttonConfirmYes.Text = Localizator.Get("WIN_BTN_CONFIRM");
            formConf.labelTextShow.Text = Localizator.Get("WIN_SPAWN_PRESET_NAME");
            formConf.confType = "SPAWN_NEW_GROUP";
            formConf.clearText = true;
            formConf.ShowDialog(this);
        }

        private void buttonLocationRename_Click(object sender, EventArgs e)
        {
            if (listBoxLocations.SelectedItem != null)
            {

                formConf.buttonConfirmNo.Text = Localizator.Get("WIN_COMPLIGHT_CLOSEBUTTON");
                formConf.buttonConfirmYes.Text = Localizator.Get("WIN_BTN_CONFIRM");
                formConf.labelTextShow.Text = Localizator.Get("WIN_SPAWN_PRESET_NAME");
                formConf.confType = "SPAWN_RENAME_GROUP";
                formConf.clearText = false;
                formConf.textBoxValueEnter.Text = listBoxLocations.SelectedItem.ToString();
                formConf.ShowDialog(this);
            }
        }

        private void buttonLocationDelete_Click(object sender, EventArgs e)
        {
            if (listBoxLocations.SelectedItem != null)
            {
                DialogResult dialogResult = MessageBox.Show(Localizator.Get("WIN_SPAWN_ASKSURE_REMOVE_GROUP"), Localizator.Get("confirmation"), MessageBoxButtons.YesNo);

                if (dialogResult == DialogResult.Yes)
                {
                    string groupName = listBoxLocations.SelectedItem.ToString();

                    listBoxLocations.Items.RemoveAt(listBoxLocations.SelectedIndex);
                    spawnListData.Remove(groupName);

                    if (listBoxLocations.Items.Count > 0)
                    {
                        listBoxLocations.SelectedIndex = 0;
                    }
                   
                }
            }
        }

        public void SetNewSpawnGroupText(string groupName)
        {
            if (listBoxLocations.Items.Contains(groupName))
            {
                MessageBox.Show(Localizator.Get("NAME_ALREADY_EXISTS"));
                return;
            }

            if (groupName.Length == 0)
            {
                return;
            }

            spawnListData.Add(groupName, new List<string>());

            listBoxLocations.Items.Add(groupName);
            listBoxLocations.Focus();
        }


        public void RenameSpawnGroup(string groupName)
        {

            if (groupName.Length == 0)
            {
                return;
            }

            if (listBoxLocations.Items.Contains(groupName))
            {
                MessageBox.Show(Localizator.Get("NAME_ALREADY_EXISTS"));
                return;
            }

            var oldGroup = listBoxLocations.SelectedItem.ToString();


            if (spawnListData.ContainsKey(oldGroup))
            {
                List<string> value = spawnListData[oldGroup];

                spawnListData.Remove(oldGroup);
                spawnListData.Add(groupName, value);
            }
            

            listBoxLocations.Items[listBoxLocations.SelectedIndex] = groupName;
            listBoxLocations.Focus();

        }

        private void buttonFuncAdd_Click(object sender, EventArgs e)
        {
            if (listBoxLocations.SelectedItem == null)
            {
                return;
            }

            formConf.buttonConfirmNo.Text = Localizator.Get("WIN_COMPLIGHT_CLOSEBUTTON");
            formConf.buttonConfirmYes.Text = Localizator.Get("WIN_BTN_CONFIRM");
            formConf.labelTextShow.Text = Localizator.Get("WIN_SPAWN_FUNC_NAME");
            formConf.confType = "SPAWN_NEW_FUNC";
            formConf.clearText = true;
            formConf.ShowDialog(this);
        }

        private void buttonFuncDelete_Click(object sender, EventArgs e)
        {
            if (listBoxLocations.SelectedItem == null)
            {
                return;
            }

            if (listBoxFuncs.SelectedItem == null)
            {
                return;
            }

            DialogResult dialogResult = MessageBox.Show(Localizator.Get("confirmText"), Localizator.Get("confirmation"), MessageBoxButtons.YesNo);

            if (dialogResult == DialogResult.Yes)
            {
                string groupName = listBoxLocations.SelectedItem.ToString();

                spawnListData[groupName].RemoveAt(listBoxFuncs.SelectedIndex);
                listBoxFuncs.Items.RemoveAt(listBoxFuncs.SelectedIndex);
                
            }
        }

        private void listBoxLocations_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxLocations.SelectedItem == null)
            {
                return;
            }

            var group = listBoxLocations.SelectedItem.ToString();

            var funcsList = spawnListData.Where(x => x.Key == group);

            listBoxFuncs.BeginUpdate();
            listBoxFuncs.Items.Clear();


            if (spawnListData.ContainsKey(group))
            {
                foreach (string value in spawnListData[group])
                {
                    listBoxFuncs.Items.Add(value);
                }
            }

           

            listBoxFuncs.EndUpdate();
        }

        public void SetNewSpawnFuncText(string name)
        {
            if (name.Length == 0)
            {
                return;
            }

            var group = listBoxLocations.SelectedItem.ToString();

            if (spawnListData.ContainsKey(group))
            {
                foreach (string value in spawnListData[group])
                {
                    if (value == name)
                    {
                        MessageBox.Show(Localizator.Get("NAME_ALREADY_EXISTS"));
                        return;
                    }
                   
                }

                spawnListData[group].Add(name);
                listBoxFuncs.Items.Add(name);
            }


        }

        void LoadSpawnFile()
        {
            if (!File.Exists(pathFile))
            {
                return;
            }

            List<string> arr = System.IO.File.ReadLines(pathFile, Encoding.UTF8).ToList();

            if (arr.Count() == 0)
            {
                return;
            }

            string firstLine = arr[0].Trim();

            if (firstLine.Length > 0)
            {
                var split = firstLine.Split(';');


                listBoxLocations.BeginUpdate();

                for (int i = 0; i < split.Length; i++)
                {
                    var groupName = split[i].Trim();

                    if (groupName.Length > 0)
                    {
                        listBoxLocations.Items.Add(groupName);
                        spawnListData.Add(groupName, new List<string>());
                    }
                }

                listBoxLocations.EndUpdate();
            }

            if (arr.Count > 1)
            {
                for (int i = 1; i < arr.Count; i++)
                {
                    var split = arr[i].Trim().Split(';');

                    if (split.Length == 2)
                    {
                        string groupName = split[0];
                        string value = split[1];
                        spawnListData[groupName].Add(value);
                    }

                }
            }

        }

        public void SaveSpawnFile()
        {

            if (listBoxLocations.Items.Count == 0 || !OrbisNeu.isInit)
            {
                return;
            }


            FileStream fs = new FileStream(pathFile, FileMode.Create);

            StreamWriter w = new StreamWriter(fs, Encoding.UTF8);

            StringBuilder groupsList = new StringBuilder();

            groupsList.Clear();

            foreach (var entry in listBoxLocations.Items)
            {
                groupsList.Append(entry.ToString() + ";");

            }

            w.WriteLine(groupsList.ToString());

            foreach (var key in spawnListData.Keys)
            {
                foreach (string value in spawnListData[key])
                {
                    w.WriteLine(key + ";" + value);
                }
            }

            w.Close();
        
        }

        private void buttonSpawnSaveBase_Click(object sender, EventArgs e)
        {
            SaveSpawnFile();
        }

        private void buttonSpawnSetRadius_Click(object sender, EventArgs e)
        {
            
            
        }

        private void buttonSpawnSetRadius_Click_1(object sender, EventArgs e)
        {
            var textVal = textBoxSpawnSetRad.Text.Trim();

            if (Utils.IsInt(textVal))
            {
                int value = Convert.ToInt32(textVal);

                if (value < 2000 || value > 25000)
                {
                    MessageBox.Show(Localizator.Get("WIN_SPAWN_RADIUS_RANGE"));
                    return;
                }

                Imports.Stack_PushString("showSpawnListRadius");
                Imports.Extern_SetSetting(value);
                Imports.Extern_Spawn_SetRadius(value);
            }
            else
            {
                MessageBox.Show(Localizator.Get("PFX_EDITOR_WRONG_INPUT_NOT_NUMBER"));
            }
        }

        private void radioButtonOverwrite_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton cb = sender as RadioButton;

            if (cb != null)
            {

                if (cb.Checked)
                {
                    buttonNewKey.Text = Utils.CapitalizeFirstLetter(Localizator.Get("radioButtonOverwrite"));
                }
                else
                {
                    buttonNewKey.Text = Localizator.Get("buttonNewKey");
                }
            }
        }
    }
}
