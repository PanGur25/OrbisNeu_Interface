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
    // The tab with waypoints and free points
    public partial class ObjectsWin
    {
        public void SetHintWPFP()
        {
            //ConsoleEx.WriteLineRed("SetHintWPFP");

            string text = String.Format(Localizator.Get("FORM_HINT_INSERT_WPFP"), OrbisNeu.keysWin.keysTable["WP_CREATEFAST"]);

            labelHintWP.Text = text;
            labelHintFP.Text = text;


        }

        private void buttonFP_Click(object sender, EventArgs e)
        {


        }

        [DllExport]
        public static void HotKey_AddWaypoint()
        {
            OrbisNeu.objectsWin.buttonWPCreate.PerformClick();
        }

        private void buttonWP_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            string name = "zCVobWaypoint";
            string vobName = textBoxWP.Text.Trim();
            bool addToNet = checkBoxWayNet.Checked;
            bool autoGenerate = checkBoxWPAutoName.Checked;

            if (vobName.Length == 0)
            {
                MessageBox.Show(Localizator.Get("WIN_OBJ_NO_EMPTY_NAME"));
                return;
            }

            if (vobName.Length > 0 && !Utils.IsOnlyLatin(vobName) && Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
            {
                MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                return;
            }

            if (vobName.All(char.IsDigit))
            {
                MessageBox.Show(Localizator.Get("WIN_OBJ_NO_WAYPOINT_NUMBERSONLY"));
                return;
            }

            if (vobName.Contains(' '))
            {
                MessageBox.Show(Localizator.Get("ERROR_NAME_CANT_CONTAIN_SPACE"));
                return;
            }


            Imports.Stack_PushString(vobName);
            int nameFound = Imports.Extern_VobNameExist(true);

            if (nameFound == 1 && !autoGenerate)
            {
                MessageBox.Show(Localizator.Get("NAME_ALREADY_EXISTS"));

                return;
            }


            ConsoleEx.WriteLineGreen("OnCreateVob: ClassDef: " + name);


            Imports.Stack_PushString(vobName);
            Imports.Stack_PushString(name);

            Imports.Extern_CreateWaypoint(addToNet, autoGenerate);

            OrbisNeu.form.Focus();
            /*
            if (vobName.Contains("_"))
            {
                string strNumber = Regex.Match(vobName, @"_\d+$").Value.Replace("_", "");
                string strName = Regex.Match(vobName, @"^.*_").Value.Replace("_", "");

                int number;
                int.TryParse(strNumber, out number);
                number++;
                textBoxWP.Text = strName + "_" + number.ToString();
            }
            */
        }

        private void buttonFP_Click_1(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;

            }
            string name = "zCVobSpot";

            string vobName = textBoxFP.Text.Trim();
            bool autoName = checkBoxAutoNameFP.Checked;
            bool ground = checkBoxFPGround.Checked;

            if (vobName.Length == 0)
            {
                MessageBox.Show(Localizator.Get("WIN_OBJ_NO_EMPTY_NAME"));
                return;
            }

            if (vobName.Length > 0 && !Utils.IsOnlyLatin(vobName) && Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
            {
                MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                return;
            }

            if (vobName.Contains(' '))
            {
                MessageBox.Show(Localizator.Get("ERROR_NAME_CANT_CONTAIN_SPACE"));
                return;
            }

            Imports.Stack_PushString(vobName);

            int nameFound = Imports.Extern_VobNameExist(false);
            if (nameFound == 1)
            {

                MessageBox.Show(Localizator.Get("NAME_ALREADY_EXISTS"));
                return;
            }

            ConsoleEx.WriteLineGreen("OnCreateVob: ClassDef: " + name);


            Imports.Stack_PushString(vobName);
            Imports.Stack_PushString(name);

            Imports.Extern_CreateFreePoint(autoName, ground);


        }

        private void button2_Click(object sender, EventArgs e)
        {
            Imports.Extern_ConnectWP();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Imports.Extern_DisconnectWP();
        }

        [DllExport]
        public static void SelectWPTab()
        {
            // ConsoleEx.WriteLineRed("SelectWPTab");
            ChangeTab(4);
        }

        private void checkBoxWayNet_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;
            Imports.Stack_PushString("addWPToNet");
            Imports.Extern_SetSetting(Convert.ToInt32(cb.Checked));
        }

        private void checkBoxWPAutoName_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;
            Imports.Stack_PushString("addWPAutoName");
            Imports.Extern_SetSetting(Convert.ToInt32(cb.Checked));
        }

        private void checkBoxFPGround_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;

            Imports.Stack_PushString("downFPToGround");
            Imports.Extern_SetSetting(Convert.ToInt32(cb.Checked));
        }

        private void checkBoxAutoNameFP_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox cb = sender as CheckBox;
            Imports.Stack_PushString("addFPAutoName");
            Imports.Extern_SetSetting(Convert.ToInt32(cb.Checked));
        }
    }
}
