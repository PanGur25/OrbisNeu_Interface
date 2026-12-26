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
    // The tab with particle effects
    public partial class ObjectsWin
    {
        [DllExport]
        public static void AddPacticleToList()
        {
            string name = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.listBoxParticles.Items.Add(name);
        }

        [DllExport]
        public static void AddPacticleToListNew()
        {
            string name = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.listBoxParticles.Items.Add(name);
            OrbisNeu.objectsWin.listBoxParticles.SelectedIndex = OrbisNeu.objectsWin.listBoxParticles.Items.Count - 1;
            OrbisNeu.objectsWin.listBoxParticles.TopIndex = OrbisNeu.objectsWin.listBoxParticles.SelectedIndex;
        }


        [DllExport]
        public static void SortPFX()
        {
            //UnionNET.partWin.listBoxParticles.Sorted = true;
            ListBox lstBox = OrbisNeu.objectsWin.listBoxParticles;
            Utils.SortListBox(lstBox);

            OrbisNeu.objectsWin.groupBoxPFX.Text += ", " + Localizator.Get("WIN_OBJ_ALL")
                + ": " + OrbisNeu.objectsWin.listBoxParticles.Items.Count;
        }

        

        private void buttonParticles_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (listBoxParticles.SelectedItem == null)
            {
                return;
            }
            string name = listBoxParticles.GetItemText(listBoxParticles.SelectedItem);


            //OrbisNeu.infoWin.AddText("Создаю PFX " + name);


            Imports.Stack_PushString(name);
            Imports.Extern_CreatePFX();
            Imports.Extern_KillPFX();

            OrbisNeu.form.Focus();
        }

        

        private void button6_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (listBoxPfxResult.SelectedItem == null)
            {
                return;
            }
            string name = listBoxParticles.GetItemText(listBoxPfxResult.SelectedItem);


            //OrbisNeu.infoWin.AddText("Создаю PFX " + name);

            Imports.Stack_PushString(name);
            Imports.Extern_CreatePFX();
            Imports.Extern_KillPFX();

            OrbisNeu.form.Focus();
        }

        private void textBoxPfxReg_KeyPress(object sender, KeyPressEventArgs e)
        {
           
        }

        private void listBoxParticles_SelectedIndexChanged(object sender, EventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (lb.SelectedItem != null)
            {
                string visual = lb.GetItemText(lb.SelectedItem);

                OrbisNeu.pfxWin.SetLastVisualSelected(visual);

                if (checkBoxShowPFXPreview.Checked && !OrbisNeu.pfxWin.Visible)
                {
                    SendRenderPFX(visual);
                }

                OrbisNeu.pfxWin.SetCurrentPFX(visual);
            }


        }

        private void listBoxPfxResult_SelectedIndexChanged(object sender, EventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (lb.SelectedItem != null)
            {
                string visual = lb.GetItemText(lb.SelectedItem);

                OrbisNeu.pfxWin.SetLastVisualSelected(visual);

                if (checkBoxShowPFXPreview.Checked && !OrbisNeu.pfxWin.Visible)
                {
                    SendRenderPFX(visual);
                }

                OrbisNeu.pfxWin.SetCurrentPFX(visual);
            }
        }


        public void SendRenderPFX(string visual)
        {
            Imports.Stack_PushString(visual);
            Imports.Extern_RenderPFX();
        }

        private void checkBoxShowPFXPreview_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;

            if (cb.Checked)
            {
                if (listBoxParticles.SelectedItem != null)
                {
                    string visual = listBoxParticles.GetItemText(listBoxParticles.SelectedItem);
                    SendRenderPFX(visual);
                }
                else if (listBoxPfxResult.SelectedItem != null)
                {
                    string visual = listBoxPfxResult.GetItemText(listBoxPfxResult.SelectedItem);
                    SendRenderPFX(visual);
                }


            }
            else
            {
                Imports.Extern_KillPFX();
            }
        }

        private void listBoxParticles_MouseDown(object sender, MouseEventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (e.Button == MouseButtons.Middle && lb != null)
            {

                int index = lb.IndexFromPoint(e.Location);

                if (index >= 0 && lb.Items.Count > 0)
                {
                    string visual = lb.GetItemText(lb.Items[index]);

                    if (checkBoxAddPFX.Checked)
                    {
                        visual += ".pfx";
                    }

                    Utils.SetCopyText(visual);
                }

            }
        }

        private void listBoxPfxResult_MouseDown(object sender, MouseEventArgs e)
        {
            ListBox lb = sender as ListBox;

            if (e.Button == MouseButtons.Middle && lb != null)
            {

                int index = lb.IndexFromPoint(e.Location);

                if (index >= 0 && lb.Items.Count > 0)
                {
                    string visual = lb.GetItemText(lb.Items[index]);

                    if (checkBoxAddPFX.Checked)
                    {
                        visual += ".pfx";
                    }

                    Utils.SetCopyText(visual);
                }

            }
        }


        // PFX SEARCH
        private Regex _searchRegexPfx = null;
        private void textBoxPfxReg_TextChanged(object sender, EventArgs e)
        {

            string strToFind = textBoxPfxReg.Text.Trim();

            if (string.IsNullOrEmpty(strToFind))
            {
                listBoxPfxResult.Items.Clear();
                // Show every item? 
                // listBoxResultItems.Items.AddRange(listBoxItems.Items);
                return;
            }

            try
            {
                // build the Regex once for the current search
                _searchRegexPfx = new Regex(Regex.Escape(strToFind),
                    RegexOptions.IgnoreCase | RegexOptions.Compiled);
            }
            catch (ArgumentException)
            {
                MessageBox.Show(Localizator.Get("BAD_REGEX"));
                return;
            }

            listBoxPfxResult.BeginUpdate();
            listBoxPfxResult.Items.Clear();

            foreach (object item in listBoxParticles.Items)
            {
                string value = listBoxParticles.GetItemText(item);

                if (_searchRegexPfx.IsMatch(value))
                {
                    listBoxPfxResult.Items.Add(value);
                }
            }

            listBoxPfxResult.EndUpdate();
        }
    }
}
