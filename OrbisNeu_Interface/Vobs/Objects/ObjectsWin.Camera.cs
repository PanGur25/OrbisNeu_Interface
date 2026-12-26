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
    // The tab with camera flights and presets
    public partial class ObjectsWin
    {
        public CameraKeyEntry camEntry;

        [DllExport]
        public static void SelectCameraTab()
        {

            ChangeTab(6);
        }

        private void buttonCamSpline_Click(object sender, EventArgs e)
        {
            Button bt = sender as Button;

            camEntry.OnInsertSplineKey();


            listBoxCameraSpline.SelectedIndex = listBoxCameraSpline.Items.Count - 1;
        }

        //========================================================


        public void InitCameraTab()
        {

        }

        // CAMERA============================================================================
        private void buttonCamInsert_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            string camName = textBoxCamName.Text.Trim();

            if (camName.Length == 0)
            {
                MessageBox.Show(Localizator.Get("ENTER_NAME"));
                return;
            }

            Imports.Stack_PushString(camName.ToUpper());

            int nameFound = Imports.Extern_VobNameExist(false);
            if (nameFound == 1)
            {

                MessageBox.Show(Localizator.Get("NAME_ALREADY_EXISTS"));
                return;
            }


            camEntry.OnInsertNewCamera(camName);

            OrbisNeu.form.Focus();
        }


        public void BlockInterfaceWhileCameraMoving(bool toggle, bool blockNewCam = false)
        {
            if (blockNewCam)
            {
                buttonCamInsert.Enabled = !toggle;
                textBoxCamName.Enabled = !toggle;
            }
            
            buttonCamSpline.Enabled = !toggle;
            buttonCamTargetSpline.Enabled = !toggle;
            listBoxCameraSpline.Enabled = !toggle;
            listBoxCameraTarget.Enabled = !toggle;
            
            checkBoxCameraHide.Enabled = !toggle;
            textBoxCamTime.Enabled = !toggle;
        }

        [DllExport]
        public static void OnToggleCamera_Interface()
        {
            bool val = Convert.ToBoolean(Imports.Stack_PeekInt());

            OrbisNeu.objectsWin.BlockInterfaceWhileCameraMoving(!val);

            //OrbisNeu.objectsWin.buttonCamMinus.Enabled = val;
            //OrbisNeu.objectsWin.buttonCamPlus.Enabled = val;
            OrbisNeu.objectsWin.buttonCamPlay.Enabled = val;
            
        }

        public void EnableInterfaceWhileCameraMoving(bool toggle)
        {
            buttonCamMinus.Enabled = toggle;
            buttonCamPlus.Enabled = toggle;
        }
        private void buttonCamPlay_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            var btn = sender as Button;

            if (camEntry.cameraRun)
            {
                camEntry.cameraRun = false;
                BlockInterfaceWhileCameraMoving(false, true);
                EnableInterfaceWhileCameraMoving(false);
                camEntry.currentKey = 0;
                labelCamKeyCurrent.Text = camEntry.currentKey.ToString();
                btn.Text = Localizator.Get("WIN_CAMERA_START");
                camEntry.OnStop();
                
            }
            else
            {
                camEntry.OnChangeTime(textBoxCamTime.Text.Trim(), checkBoxCameraHide.Checked);
                camEntry.cameraRun = true;
                BlockInterfaceWhileCameraMoving(true, true);
                EnableInterfaceWhileCameraMoving(true);
                camEntry.currentKey = 0;
                labelCamKeyCurrent.Text = camEntry.currentKey.ToString();
                btn.Text = Localizator.Get("WIN_CAMERA_STOP");
                camEntry.OnRun();
                
            }
            
        }

        private void buttonCamTargetSpline_Click(object sender, EventArgs e)
        {
            camEntry.OnInsertTargetKey();

            listBoxCameraTarget.SelectedIndex = listBoxCameraTarget.Items.Count - 1;
        }

        private void buttonCameraStop_Click(object sender, EventArgs e)
        {
            camEntry.OnStop();
        }

        private void textBoxCamTime_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) &&
         (e.KeyChar != '.'))
            {
                e.Handled = true;
            }

            // only allow one decimal point
            if ((e.KeyChar == '.') && ((sender as TextBox).Text.IndexOf('.') > -1))
            {
                e.Handled = true;
            }

            
        }

        private void textBoxCamTime_KeyUp(object sender, KeyEventArgs e)
        {
            camEntry.OnChangeTime(textBoxCamTime.Text.Trim(), checkBoxCameraHide.Checked);
        }

        private void checkBoxCameraHide_CheckedChanged(object sender, EventArgs e)
        {
            camEntry.OnChangeTime(textBoxCamTime.Text.Trim(), checkBoxCameraHide.Checked);
        }

        private void buttonCamPlus_Click(object sender, EventArgs e)
        {
            if (camEntry.currentKey < Imports.Extern_CameraGetMaxKey())
            {
                camEntry.currentKey += 1;
                labelCamKeyCurrent.Text = camEntry.currentKey.ToString();
                camEntry.OnUpdateKey();
                
            }


        }

        private void buttonCamMinus_Click(object sender, EventArgs e)
        {
            if (camEntry.currentKey > 0)
            {
                camEntry.currentKey -= 1;
                labelCamKeyCurrent.Text = camEntry.currentKey.ToString();
                camEntry.OnUpdateKey();
                
            }
        }


        private void labelCamGotoKey_Click(object sender, EventArgs e)
        {

        }

        private void toolStripMenuItemCamRemove_Click(object sender, EventArgs e)
        {
            int index = listBoxCameraSpline.SelectedIndex;
            if (index != -1)
            {

                DialogResult dialogResult = MessageBox.Show(Localizator.Get("WIN_MSG_CONFIRM_REMOVEVOB"), Localizator.Get("WIN_MSG_CONFIRM"), MessageBoxButtons.YesNo);
                if (dialogResult == DialogResult.Yes)
                {
                    Imports.Extern_RemoveSplineKeyByIndex(index);
                }


               
            }
        }

        private void listBoxCameraTarget_DoubleClick(object sender, EventArgs e)
        {
           
        }

        private void listBoxCameraTarget_MouseClick(object sender, MouseEventArgs e)
        {
            int index = listBoxCameraTarget.SelectedIndex;

            if (index != -1)
            {
                Imports.Extern_SelectTargetKeyByIndex(index);
            }

            listBoxCameraTarget.SelectedIndex = index;

        }

        private void listBoxCameraSpline_MouseClick(object sender, MouseEventArgs e)
        {
            int index = listBoxCameraSpline.SelectedIndex;

            if (index != -1)
            {
                Imports.Extern_SelectSplineKeyByIndex(index);
            }

            listBoxCameraSpline.SelectedIndex = index;

        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            int index = listBoxCameraTarget.SelectedIndex;
            if (index != -1)
            {

                DialogResult dialogResult = MessageBox.Show(Localizator.Get("WIN_MSG_CONFIRM_REMOVEVOB"), Localizator.Get("WIN_MSG_CONFIRM"), MessageBoxButtons.YesNo);
                if (dialogResult == DialogResult.Yes)
                {
                    Imports.Extern_RemoveTargetKeyByIndex(index);
                }

                
            }
        }

        private void stInsertNewKeyHere_Click(object sender, EventArgs e)
        {
            int index = listBoxCameraSpline.SelectedIndex;

            if (index != -1)
            {
                Imports.Extern_InsertPosKeyAtIndex(index);
            }
        }

        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
            int index = listBoxCameraTarget.SelectedIndex;

            if (index != -1)
            {
                Imports.Extern_InsertTargetKeyAtIndex(index);
            }
        }

        //========= CAMERA PRESETS

        [DllExport]
        public static void AddCameraPresetToList()
        {
            string presetName = Imports.Stack_PeekString();
            OrbisNeu.objectsWin.listBoxPresetsCamera.Items.Add(presetName);
        }

        private void listBoxPresetsCamera_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxPresetsCamera.SelectedItem == null)
            {
                buttonPresetRemove.Enabled = false;
                buttonPresetUpdate.Enabled = false;
                return;
            }
            else
            {
                buttonPresetRemove.Enabled = true;
                buttonPresetUpdate.Enabled = true;
            }
        }

        private void buttonPresetsInsert_Click(object sender, EventArgs e)
        {
            if (OrbisNeu.form.toolStripButtonMaterial.Checked)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_VOBCATALOG_POLYSELECT_TURNOFF"));
                Imports.Extern_PrintRed();
                return;
            }

            if (listBoxPresetsCamera.SelectedItem == null)
            {
                return;
            }

            string presetName = listBoxPresetsCamera.SelectedItem.ToString();

            Imports.Stack_PushString(presetName);
            Imports.Extern_Camera_CreateVobFromPreset();
        }

        private void buttonPresetRemove_Click(object sender, EventArgs e)
        {

        }

        private void buttonPresetCreate_Click(object sender, EventArgs e)
        {

        }

        private void buttonPresetUpdate_Click(object sender, EventArgs e)
        {

        }

        private void checkBoxAutoRenameKeys_CheckedChanged(object sender, EventArgs e)
        {
            Imports.Stack_PushString("bCameraAutoRenameKeys");
            Imports.Extern_SetSetting(Convert.ToInt32(checkBoxAutoRenameKeys.Checked));
        }
    }
}
