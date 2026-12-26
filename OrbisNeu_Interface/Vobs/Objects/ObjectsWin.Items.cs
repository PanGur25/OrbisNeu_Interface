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
    // The tab with items and their locator
    public partial class ObjectsWin
    {
        [DllExport]
        public static void AddItemToList()
        {
            ListBox listBox = OrbisNeu.objectsWin.listBoxItems;
            string name = Imports.Stack_PeekString();

            int index = listBox.Items.Add(name);
        }

        [DllExport]
        public static void SortItems()
        {
            //UnionNET.partWin.listBoxItems.Sorted = true;
            Utils.SortListBox(OrbisNeu.objectsWin.listBoxItems);

            OrbisNeu.objectsWin.groupBoxObjItems.Text += ", " + Localizator.Get("WIN_OBJ_ALL")
                + ": " + OrbisNeu.objectsWin.listBoxItems.Items.Count;
        }




        private void buttonItems_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (listBoxItems.SelectedItem == null)
            {
                return;
            }
            string name = listBoxItems.GetItemText(listBoxItems.SelectedItem);

            //Console.WriteLine("Create item: " + name);


            //OrbisNeu.infoWin.AddText("Создаю Item " + name);

            Imports.Extern_KillPreviewItem();

            //ConsoleEx.WriteLineYellow("=========================");
            Imports.Stack_PushString(name);
            Imports.Extern_CreateItem();
            //ConsoleEx.WriteLineYellow("=========================");
            OrbisNeu.form.Focus();



        }


        private void textBoxItems_KeyPress(object sender, KeyPressEventArgs e)
        {
            
        }

        private void textBoxItems_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void button5_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (listBoxResultItems.SelectedItem == null)
            {
                return;
            }

            string name = listBoxResultItems.GetItemText(listBoxResultItems.SelectedItem);

            //Console.WriteLine("Create item: " + name);


            //OrbisNeu.infoWin.AddText("Создаю Item " + name);
            Imports.Extern_KillPreviewItem();
            Imports.Stack_PushString(name);
            Imports.Extern_CreateItem();

            OrbisNeu.form.Focus();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            string name = "";
            string count = textBoxItemCount.Text.Trim();

            if (count == String.Empty)
            {
                count = "1";
            }

            if (listBoxResultItems.SelectedItem != null)
            {
                name = listBoxResultItems.GetItemText(listBoxResultItems.SelectedItem).Trim();


            }
            else if (listBoxItems.SelectedItem != null)
            {
                name = listBoxItems.GetItemText(listBoxItems.SelectedItem).Trim();
            }

            if (name != String.Empty)
            {
                if (OrbisNeu.propWin.tabControlProps.SelectedIndex == 2 && OrbisNeu.propWin.dataGridViewItems.Visible
                    && OrbisNeu.propWin.buttonContainerApply.Enabled
                    )
                {
                    OrbisNeu.propWin.dataGridViewItems.Rows.Add(name, count);
                }
            }
        }

        private void textBoxItemCount_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && !Utils.IsNumberInput(e.KeyChar, false, false))
            {
                e.Handled = true;
            }

            // only allow one decimal point
            if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
            {
                e.Handled = true;
            }
        }

        public void SendRenderItems(string visual)
        {
            Imports.Stack_PushString(visual);
            Imports.Extern_RenderItem();
        }


        private void checkBoxItemShow_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;

            if (cb.Checked)
            {
                if (listBoxItems.SelectedItem != null)
                {
                    string visual = listBoxItems.GetItemText(listBoxItems.SelectedItem);
                    SendRenderItems(visual);
                }
                else if (listBoxResultItems.SelectedItem != null)
                {
                    string visual = listBoxResultItems.GetItemText(listBoxResultItems.SelectedItem);
                    SendRenderItems(visual);
                }


            }
            else
            {
                Imports.Extern_KillPreviewItem();
            }
        }

        private void listBoxItems_SelectedIndexChanged(object sender, EventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (lb.SelectedItem != null)
            {
                string visual = lb.GetItemText(lb.SelectedItem);

                if (OrbisNeu.grassWin.checkBoxGrassWinCopyName.Checked)
                {
                    OrbisNeu.grassWin.textBoxGrassWinModel.Text = visual;
                    OrbisNeu.grassWin.buttonGrassWinApply_Click(null, null);
                }

                if (checkBoxItemShow.Checked)
                {
                    SendRenderItems(visual);
                }
            }
        }

        private void listBoxResultItems_SelectedIndexChanged(object sender, EventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (lb.SelectedItem != null)
            {
                string visual = lb.GetItemText(lb.SelectedItem);

                if (OrbisNeu.grassWin.checkBoxGrassWinCopyName.Checked)
                {
                    OrbisNeu.grassWin.textBoxGrassWinModel.Text = visual;
                    OrbisNeu.grassWin.buttonGrassWinApply_Click(null, null);
                }


                if (checkBoxItemShow.Checked)
                {
                    SendRenderItems(visual);
                }
            }
        }

        private void trackBarLocatorRad_ValueChanged(object sender, EventArgs e)
        {
            labelItemLocatorRadius.Text = Localizator.Get("labelItemLocatorRadius") + trackBarLocatorRad.Value;
            labelItemLocatorRadius.Refresh();

            Imports.Stack_PushString("itemLocatorRadius");
            Imports.Extern_SetSetting(trackBarLocatorRad.Value);
        }

        private void checkBoxLocatorEnabled_CheckedChanged(object sender, EventArgs e)
        {
            var locatorCheck = sender as CheckBox;

            Imports.Stack_PushString("itemLocatorEnabled");
            Imports.Extern_SetSetting(Convert.ToInt32(locatorCheck.Checked));
        }

        private void checkBoxLocatorOnlySusp_CheckedChanged(object sender, EventArgs e)
        {
            var locatorCheck = sender as CheckBox;

            Imports.Stack_PushString("itemLocatorOnlySusp");
            Imports.Extern_SetSetting(Convert.ToInt32(locatorCheck.Checked));
        }


        private void checkBoxLocatorByName_CheckedChanged(object sender, EventArgs e)
        {
            var locatorCheck = sender as CheckBox;

            Imports.Stack_PushString("itemLocatorOnlyByName");
            Imports.Extern_SetSetting(Convert.ToInt32(locatorCheck.Checked));

            if (locatorCheck.Checked)
            {
                textBoxLocatorByName_TextChanged(null, null);
            }
        }

        private void textBoxLocatorByName_TextChanged(object sender, EventArgs e)
        {
            if (!OrbisNeu.isInit)
            {
                return;
            }

            var text = textBoxLocatorByName.Text.Trim();

            //ConsoleEx.WriteLineRed(text);

            if (text.Length > 0)
            {
                if (text.Contains(' '))
                {
                    MessageBox.Show(Localizator.Get("ERROR_NAME_CANT_CONTAIN_SPACE"));
                    return;
                }

                if (!Utils.IsOnlyLatin(text))
                {
                    MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                    return;
                }
            }

            Imports.Stack_PushString(text);
            Imports.Stack_PushString("itemLocatorNameSearch");
            Imports.Extern_SetSettingStr();
        }

        private void listBoxItems_MouseDown(object sender, MouseEventArgs e)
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

        private void listBoxResultItems_MouseDown(object sender, MouseEventArgs e)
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

        private void comboBoxLocatorItemType_SelectedIndexChanged(object sender, EventArgs e)
        {
            Imports.Stack_PushInt(comboBoxLocatorItemType.SelectedIndex);

            Imports.Extern_SetLocatorItemType();
        }


        // Search of items
        private Regex _searchRegex = null;
        

        
        private void textBoxItems_TextChanged(object sender, EventArgs e)
        {
            string strToFind = textBoxItems.Text.Trim();

            if (string.IsNullOrEmpty(strToFind))
            {
                listBoxResultItems.Items.Clear();
                // Show every item? 
                // listBoxResultItems.Items.AddRange(listBoxItems.Items);
                return;
            }

            try
            {
                // build the Regex once for the current search
                _searchRegex = new Regex(Regex.Escape(strToFind),
                    RegexOptions.IgnoreCase | RegexOptions.Compiled);
            }
            catch (ArgumentException)
            {
                MessageBox.Show(Localizator.Get("BAD_REGEX"));
                return;
            }


            listBoxResultItems.BeginUpdate();
            listBoxResultItems.Items.Clear();

            foreach (object item in listBoxItems.Items)
            {
                string value = listBoxItems.GetItemText(item);

                if (_searchRegex.IsMatch(value))
                {
                    listBoxResultItems.Items.Add(value);
                }
            }

            listBoxResultItems.EndUpdate();
        }
    }
}
