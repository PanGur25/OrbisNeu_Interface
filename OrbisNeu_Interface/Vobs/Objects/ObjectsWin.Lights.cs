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
    // The tab with light presets
    public partial class ObjectsWin
    {
        private bool lightVobSelected;
        private bool suppressLightPresetDirtyState;

        [DllExport]
        public static void SelectLightTab()
        {

            ChangeTab(7);
        }

        [DllExport]
        public static void AddLightPresetToList()
        {
            string presetName = Imports.Stack_PeekString();
            OrbisNeu.objectsWin.listBoxLightPresets.Items.Add(presetName);
        }

        [DllExport]
        public static void UpdateLightPresetView()
        {
            OrbisNeu.objectsWin.suppressLightPresetDirtyState = true;
            bool staticLight = Imports.Stack_PeekBool();
            if (staticLight)
                OrbisNeu.objectsWin.radioButtonLightVobStatic.Checked = true;
            else
                OrbisNeu.objectsWin.radioButtonLightVobDynamic.Checked = true;

            int lightQuality = Imports.Stack_PeekInt();
            OrbisNeu.objectsWin.comboBoxLightVobLightQuality.SelectedIndex = lightQuality;
            OrbisNeu.objectsWin.comboBoxLightVobLightQuality.Enabled = !staticLight;

            int range = Imports.Stack_PeekInt();
            OrbisNeu.objectsWin.numericUpDownLightVobRange.Value = range;

            OrbisNeu.objectsWin.listBoxLightPresetColors.Items.Clear();
            int colorsCount = Imports.Stack_PeekInt();
            for (int i = 0; i < colorsCount; ++i)
            {
                Color color = Color.FromArgb(Imports.Stack_PeekInt());
                OrbisNeu.objectsWin.listBoxLightPresetColors.Items.Add(color);
            }

            float colorAniFPS = Imports.Stack_PeekFloat() * 1000.0f;
            OrbisNeu.objectsWin.textBoxLightVobColorAniFPS.Text = colorAniFPS.ToString(CultureInfo.InvariantCulture);

            bool colorAniSmooth = Imports.Stack_PeekBool();
            OrbisNeu.objectsWin.checkBoxLightVobColorAniSmooth.Checked = colorAniSmooth;

            OrbisNeu.objectsWin.listBoxLightPresetRangeAniScales.Items.Clear();
            int rangeAniScalesCount = Imports.Stack_PeekInt();
            for (int i = 0; i < rangeAniScalesCount; ++i)
            {
                float rangeAniScale = Imports.Stack_PeekFloat();
                OrbisNeu.objectsWin.listBoxLightPresetRangeAniScales.Items.Add(rangeAniScale.ToString(CultureInfo.InvariantCulture));
            }

            float rangeAniFPS = Imports.Stack_PeekFloat() * 1000.0f;
            OrbisNeu.objectsWin.textBoxLightVobRangeAniFPS.Text = rangeAniFPS.ToString(CultureInfo.InvariantCulture);

            bool rangeAniSmooth = Imports.Stack_PeekBool();
            OrbisNeu.objectsWin.checkBoxLightVobRangeAniSmooth.Checked = rangeAniSmooth;
            OrbisNeu.objectsWin.suppressLightPresetDirtyState = false;
            OrbisNeu.objectsWin.buttonSaveLightPresets.Enabled = false;
        }

        [DllExport]
        public static void OnSelectLightVob()
        {
            string vobName = Imports.Stack_PeekString();
            string presetName = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.textBoxLightVobName.Text = vobName;
            OrbisNeu.objectsWin.textBoxLightVobPresetName.Text = presetName;

            OrbisNeu.objectsWin.UpdateLightWindow(true);

            if (!OrbisNeu.objectsWin.checkBoxIgnorePreset.Checked)
            {
                OrbisNeu.objectsWin.SelectPresetForLightVob(presetName);
            }
            
        }

        [DllExport]
        public static void OnDeselectLightVob()
        {
            OrbisNeu.objectsWin.textBoxLightVobName.Text = "";
            OrbisNeu.objectsWin.textBoxLightVobPresetName.Text = "";

            if (OrbisNeu.objectsWin.listBoxLightPresets.SelectedItem != null)
            {
                Imports.Stack_PushString(OrbisNeu.objectsWin.listBoxLightPresets.SelectedItem.ToString());
                Imports.Extern_Light_QueryPresetData();
            }

            OrbisNeu.objectsWin.UpdateLightWindow(false);
        }

        private void SelectPresetForLightVob(string presetName)
        {
            int presetIndex = -1;
            for (int i = 0; i < listBoxLightPresets.Items.Count; ++i)
            {
                if (String.Equals(listBoxLightPresets.Items[i].ToString(), presetName, StringComparison.OrdinalIgnoreCase))
                {
                    presetIndex = i;
                    break;
                }
            }

            if (presetIndex == -1)
            {
                listBoxLightPresets.SelectedIndex = -1;
                //MessageBox.Show(Localizator.Get("WIN_LIGHT_PRESET_NOT_FOUND"), "Light preset", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            listBoxLightPresets.SelectedIndex = presetIndex;
            Imports.Stack_PushString(listBoxLightPresets.Items[presetIndex].ToString());
            Imports.Extern_Light_QueryPresetData();
        }

        private void PushLightPresetData()
        {
            Imports.Stack_PushBool(checkBoxLightVobRangeAniSmooth.Checked);

            float value = 0.0f;
            float.TryParse(textBoxLightVobRangeAniFPS.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            Imports.Stack_PushFloat(value * 0.001f);

            foreach (string item in listBoxLightPresetRangeAniScales.Items)
            {
                value = 0.0f;
                float.TryParse(item, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
                Imports.Stack_PushFloat(value);
            }

            Imports.Stack_PushInt(listBoxLightPresetRangeAniScales.Items.Count);

            Imports.Stack_PushBool(checkBoxLightVobColorAniSmooth.Checked);

            value = 0.0f;
            float.TryParse(textBoxLightVobColorAniFPS.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            Imports.Stack_PushFloat(value * 0.001f);

            foreach (Color item in listBoxLightPresetColors.Items)
                Imports.Stack_PushInt(item.ToArgb());

            Imports.Stack_PushInt(listBoxLightPresetColors.Items.Count);

            Imports.Stack_PushInt((int)numericUpDownLightVobRange.Value);
            Imports.Stack_PushInt(comboBoxLightVobLightQuality.SelectedIndex);
            Imports.Stack_PushBool(radioButtonLightVobStatic.Checked);
        }

        private void lightPresetControl_ValueChanged(object sender, EventArgs e)
        {
            MarkLightPresetDirty();
        }

        private void MarkLightPresetDirty()
        {
            if (suppressLightPresetDirtyState || listBoxLightPresets.SelectedItem == null)
                return;

            buttonSaveLightPresets.Enabled = true;
        }

        private void radioButtonLightVobStatic_CheckedChanged(object sender, EventArgs e)
        {
            comboBoxLightVobLightQuality.Enabled = false;
            MarkLightPresetDirty();
        }

        private void radioButtonLightVobDynamic_CheckedChanged(object sender, EventArgs e)
        {
            comboBoxLightVobLightQuality.Enabled = true;
            MarkLightPresetDirty();
        }

        private void buttonCreateLightVob_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            if (listBoxLightPresets.SelectedItem == null)
                PushLightPresetData();

            Imports.Stack_PushString(listBoxLightPresets.SelectedItem != null ? listBoxLightPresets.SelectedItem.ToString() : "");
            Imports.Stack_PushString(textBoxLightVobName.Text);
            Imports.Extern_Light_CreateVob();
        }
        private void buttonApplyChangesLight_Click(object sender, EventArgs e)
        {
            /*
            // Apply to vob if selected
            if (lightVobSelected)
            {
                PushLightPresetData();
                Imports.Stack_PushString(textBoxLightVobName.Text);
                Imports.Stack_PushString("");
                Imports.Extern_Light_ApplyChanges();
            }

            // Apply to preset if selected
            if (listBoxLightPresets.SelectedItem != null)
            {
                PushLightPresetData();
                Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
                if (Imports.Extern_Light_ApplyPresetChanges() == 1)
                    buttonSaveLightPresets.Enabled = true;
            }
            */

            if (listBoxLightPresets.SelectedItem != null)
            {
                PushLightPresetData();
                Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
                if (Imports.Extern_Light_ApplyPresetChanges() == 1)
                    buttonSaveLightPresets.Enabled = true;


                Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
                Imports.Extern_Light_UsePresetOnLightVob();
            }
            else
            {
                if (lightVobSelected)
                {
                    PushLightPresetData();
                    Imports.Stack_PushString(textBoxLightVobName.Text);
                    Imports.Stack_PushString("");
                    Imports.Extern_Light_ApplyChanges();
                }
            }

            

           
        }

        private void buttonAddLightPresetColor_Click(object sender, EventArgs e)
        {
            if (colorDialogLightPresetColor.ShowDialog(this) != DialogResult.OK)
                return;

            listBoxLightPresetColors.Items.Add(colorDialogLightPresetColor.Color);
            MarkLightPresetDirty();
        }

        private void buttonRemoveLightPresetColor_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresetColors.Items.Count == 1)
                return;

            listBoxLightPresetColors.Items.RemoveAt((listBoxLightPresetColors.SelectedIndex != -1) ? listBoxLightPresetColors.SelectedIndex : listBoxLightPresetColors.Items.Count - 1);
            MarkLightPresetDirty();
        }

        private void buttonMoveLightPresetColorUp_Click(object sender, EventArgs e)
        {
            int index = listBoxLightPresetColors.SelectedIndex;
            if (index == -1)
                return;

            var item = listBoxLightPresetColors.Items[index];
            listBoxLightPresetColors.Items.RemoveAt(index);

            index = Math.Min(Math.Max(index - 1, 0), Math.Max(listBoxLightPresetColors.Items.Count - 1, 0));
            listBoxLightPresetColors.Items.Insert(index, item);

            listBoxLightPresetColors.SelectedIndex = index;
            MarkLightPresetDirty();
        }

        private void buttonMoveLightPresetColorDown_Click(object sender, EventArgs e)
        {
            int index = listBoxLightPresetColors.SelectedIndex;
            if (index == -1)
                return;

            var item = listBoxLightPresetColors.Items[index];
            listBoxLightPresetColors.Items.RemoveAt(index);

            index = Math.Min(Math.Max(index + 1, 0), listBoxLightPresetColors.Items.Count);
            listBoxLightPresetColors.Items.Insert(index, item);

            listBoxLightPresetColors.SelectedIndex = index;
            MarkLightPresetDirty();
        }

        private object listBoxLightPresetsPreviouslySelectedItem = null;
        private void listBoxLightPresets_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxLightPresets.SelectedItem == listBoxLightPresetsPreviouslySelectedItem)
                listBoxLightPresets.SelectedItem = null;

            if (listBoxLightPresets.SelectedItem != null)
            {
                Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
                Imports.Extern_Light_QueryPresetData();
            }

            listBoxLightPresetsPreviouslySelectedItem = listBoxLightPresets.SelectedItem;
            UpdateLightWindow(lightVobSelected);
            buttonSaveLightPresets.Enabled = false;
        }

        private void listBoxLightPresetColors_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index == -1)
                return;

            ListBox colorListBox = (ListBox)sender;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            uint color = (uint)((Color)colorListBox.Items[e.Index]).ToArgb();
            color = color & 0x00FFFFFFu;
            color = color | 0xFF000000u;

            e = new DrawItemEventArgs(
                e.Graphics,
                e.Font,
                e.Bounds,
                e.Index,
                selected ? e.State ^ DrawItemState.Selected : e.State,
                e.ForeColor,
                selected ? Color.Red : Color.Black
            );

            e.DrawBackground();

            e.Graphics.FillRectangle(new SolidBrush(Color.FromArgb((int)color)), new Rectangle(e.Bounds.X + 1, e.Bounds.Y + 1, e.Bounds.Width - 2, e.Bounds.Height - 2));

            e.DrawFocusRectangle();
        }

        private void listBoxLightPresetColors_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index = listBoxLightPresetColors.IndexFromPoint(e.Location);
            if (index == -1)
                return;

            int color = ((Color)listBoxLightPresetColors.Items[index]).ToArgb();

            colorDialogLightPresetColor.Color = Color.FromArgb(color);

            if (colorDialogLightPresetColor.ShowDialog(this) != DialogResult.OK)
                return;

            listBoxLightPresetColors.Items[index] = colorDialogLightPresetColor.Color;
            MarkLightPresetDirty();
        }

        private void buttonAddLightRangeScale_Click(object sender, EventArgs e)
        {
            string text = "";
            if (ShowInputDialog(ref text, this) != DialogResult.OK)
                return;

            float value = 0.0f;
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return;

            listBoxLightPresetRangeAniScales.Items.Add(value.ToString(CultureInfo.InvariantCulture));
            MarkLightPresetDirty();
        }

        private void buttonRemoveLightRangeScale_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresetRangeAniScales.Items.Count == 0)
                return;

            listBoxLightPresetRangeAniScales.Items.RemoveAt((listBoxLightPresetRangeAniScales.SelectedIndex != -1) ? listBoxLightPresetRangeAniScales.SelectedIndex : listBoxLightPresetRangeAniScales.Items.Count - 1);
            MarkLightPresetDirty();
        }

        private void buttonMoveLightPresetRangeAniScaleUp_Click(object sender, EventArgs e)
        {
            int index = listBoxLightPresetRangeAniScales.SelectedIndex;
            if (index == -1)
                return;

            var item = listBoxLightPresetRangeAniScales.Items[index];
            listBoxLightPresetRangeAniScales.Items.RemoveAt(index);

            index = Math.Min(Math.Max(index - 1, 0), Math.Max(listBoxLightPresetRangeAniScales.Items.Count - 1, 0));
            listBoxLightPresetRangeAniScales.Items.Insert(index, item);

            listBoxLightPresetRangeAniScales.SelectedIndex = index;
            MarkLightPresetDirty();
        }

        private void buttonMoveLightPresetRangeAniScaleDown_Click(object sender, EventArgs e)
        {
            int index = listBoxLightPresetRangeAniScales.SelectedIndex;
            if (index == -1)
                return;

            var item = listBoxLightPresetRangeAniScales.Items[index];
            listBoxLightPresetRangeAniScales.Items.RemoveAt(index);

            index = Math.Min(Math.Max(index + 1, 0), listBoxLightPresetRangeAniScales.Items.Count);
            listBoxLightPresetRangeAniScales.Items.Insert(index, item);

            listBoxLightPresetRangeAniScales.SelectedIndex = index;
            MarkLightPresetDirty();
        }

        private void listBoxLightPresetRangeAniScales_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index = listBoxLightPresetRangeAniScales.IndexFromPoint(e.Location);
            if (index == -1)
                return;

            string text = listBoxLightPresetRangeAniScales.Items[index].ToString();
            if (ShowInputDialog(ref text, this) != DialogResult.OK)
                return;

            listBoxLightPresetRangeAniScales.Items[index] = text;
            MarkLightPresetDirty();
        }

        private void buttonNewLightPreset_Click(object sender, EventArgs e)
        {
            var presetName = textBoxLightPresetName.Text.ToUpper();

            if (presetName.Length == 0)
            {
                MessageBox.Show(Localizator.Get("WIN_OBJ_NO_EMPTY_NAME"));
                return;
            }

            if (listBoxLightPresets.Items.Contains(presetName))
            {
                MessageBox.Show(Localizator.Get("MSG_COMMON_NO_UNIQUE_NAME"));
                return;
            }

            if (!Utils.IsOnlyLatin(presetName) && Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
            {
                MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                return;
            }

            listBoxLightPresets.Items.Add(presetName);
            buttonSaveLightPresets.Enabled = true;

            PushLightPresetData();
            Imports.Stack_PushString(presetName);
            Imports.Extern_Light_AddPreset();
        }

        private void buttonDeleteSelectedLightPreset_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresets.SelectedIndex == -1)
                return;

            Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
            Imports.Extern_Light_DeletePreset();
            listBoxLightPresets.Items.RemoveAt(listBoxLightPresets.SelectedIndex);

            buttonSaveLightPresets.Enabled = true;
        }
        private void buttonSaveLightPresets_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresets.SelectedItem != null)
            {
                PushLightPresetData();
                Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
                if (Imports.Extern_Light_ApplyPresetChanges() == 0)
                    return;
            }

            Imports.Extern_Light_SavePresets();
            buttonSaveLightPresets.Enabled = false;
        }

        private void listBoxLightPresets_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index = listBoxLightPresets.IndexFromPoint(e.Location);
            if (index == -1)
                return;

            string text = listBoxLightPresets.Items[index].ToString();
            if (ShowInputDialog(ref text, this) != DialogResult.OK)
                return;

            text = text.ToUpper();
            if (text.Length == 0)
            {
                MessageBox.Show(Localizator.Get("WIN_OBJ_NO_EMPTY_NAME"));
                return;
            }

            if (listBoxLightPresets.Items.Contains(text))
            {
                MessageBox.Show(Localizator.Get("MSG_COMMON_NO_UNIQUE_NAME"));
                return;
            }

            if (!Utils.IsOnlyLatin(text) && Utils.IsOptionActive("checkBoxOnlyLatinInInput"))
            {
                MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                return;
            }

            Imports.Stack_PushString(text);
            Imports.Stack_PushString(listBoxLightPresets.Items[index].ToString());
            Imports.Extern_Light_UpdatePresetName();
            listBoxLightPresets.Items[index] = text;
            buttonSaveLightPresets.Enabled = true;
        }
        private void buttonUpdateLightPresetOnLightVobs_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresets.SelectedItem == null)
                return;

            DialogResult res = MessageBox.Show(Localizator.Get("askSure"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

            if (res != DialogResult.OK)
            {
                return;
            }

            Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
            Imports.Extern_Light_ApplyPresetOnLightVobs();
        }

        private void buttonUpdateLightPresetFromLightVob_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresets.SelectedItem == null)
                return;

            Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
            if (Imports.Extern_Light_UpdatePresetFromLightVob() == 1)
                buttonSaveLightPresets.Enabled = true;
        }

        private void buttonUsePresetOnLightVob_Click(object sender, EventArgs e)
        {
            if (listBoxLightPresets.SelectedItem == null)
                return;

            Imports.Stack_PushString(listBoxLightPresets.SelectedItem.ToString());
            Imports.Extern_Light_UsePresetOnLightVob();
        }

        private void checkBoxShowLightVobRadius_CheckedChanged(object sender, EventArgs e)
        {
            Imports.Stack_PushString("showLightRadiusVob");
            Imports.Extern_SetSetting(Convert.ToInt32(checkBoxShowLightVobRadius.Checked));
        }

        private void checkBoxShowLightVobInstantCompile_CheckedChanged(object sender, EventArgs e)
        {
            Imports.Extern_Light_DynamicCompile(checkBoxLightVobInstantCompile.Checked);
        }

        private void panelColor_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            
        }

        private void panelColor_MouseClick(object sender, MouseEventArgs e)
        {
            ColorDialog colorDialog = new ColorDialog();

            colorDialog.Color = panelColor.BackColor;

            if (colorDialog.ShowDialog(this) == DialogResult.OK)
            {
                panelColor.BackColor = colorDialog.Color;

                Imports.Stack_PushString("sphereWireColorR");
                Imports.Extern_SetSetting(colorDialog.Color.R);

                Imports.Stack_PushString("sphereWireColorG");
                Imports.Extern_SetSetting(colorDialog.Color.G);

                Imports.Stack_PushString("sphereWireColorB");
                Imports.Extern_SetSetting(colorDialog.Color.B);


            }
        }

        private void checkBoxShowLightRadiusAsText_CheckedChanged(object sender, EventArgs e)
        {
            Imports.Stack_PushString("bDrawRadiusValue");
            Imports.Extern_SetSetting(Convert.ToInt32(checkBoxShowLightRadiusAsText.Checked));
            //checkBoxShowLightRadiusAsText
        }

        private void comboBoxSphereType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (OrbisNeu.isInit)
            {
                Imports.Stack_PushString("sphereDrawMode");
                Imports.Extern_SetSetting(comboBoxSphereType.SelectedIndex);
            }
        }

        void UpdateLightWindow(bool isLightVobSelected)
        {
            lightVobSelected = isLightVobSelected;
            buttonApplyChangesLight.Enabled = lightVobSelected || listBoxLightPresets.SelectedItem != null;
            buttonUpdateLightPresetFromLightVob.Enabled = lightVobSelected;
            buttonUsePresetOnLightVob.Enabled = lightVobSelected;
        }

        [DllExport]
        public static void UpdateLightWindowButtons()
        {
            int mode = Imports.Stack_PeekInt();

            OrbisNeu.objectsWin.UpdateLightWindow(Convert.ToBoolean(mode));

        }
    }
}
