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
    // The tab with triggers and movers
    public partial class ObjectsWin
    {
        public TriggerEntry triggerEntry = new TriggerEntry();

        private void listBoxActionType_SelectedIndexChanged(object sender, EventArgs e)
        {

            string name = listBoxActionType.GetItemText(listBoxActionType.SelectedItem);
            triggerEntry.currentActionIndex = listBoxActionType.SelectedIndex;
        }

        private void buttonKeyMinus_Click(object sender, EventArgs e)
        {
            if (triggerEntry.m_kf_pos >= 1)
            {
                triggerEntry.m_kf_pos--;

                Imports.Extern_SetToKeyPos(triggerEntry.m_kf_pos);
                UpdateCurrentKeyLabel();
            }


        }


        private void UpdateCurrentKeyLabel()
        {
            int keyMax = triggerEntry.maxKey - 1;

            if (keyMax < 0) keyMax = 0;


            labelCurrentKey.Text = triggerEntry.m_kf_pos.ToString() + "/" + keyMax.ToString();
        }

        private void buttonKeyPlus_Click(object sender, EventArgs e)
        {
            if (triggerEntry.m_kf_pos + 1 < triggerEntry.maxKey)
            {
                triggerEntry.m_kf_pos++;
                Imports.Extern_SetToKeyPos(triggerEntry.m_kf_pos);
                UpdateCurrentKeyLabel();
            }



        }


        public void UpdateTriggerWindow(bool block = true, bool collisionBlock = true)
        {
            labelTriggerName.Text = triggerEntry.name;
            labelTriggerClassName.Text = triggerEntry.className;

            UpdateCurrentKeyLabel();
            checkBoxDyn.Checked = triggerEntry.dynColl;
            checkBoxStat.Checked = triggerEntry.statColl;

            if (listBoxActionType.SelectedItem == null)
            {
                //listBoxActionType.SelectedIndex = 0;
            }

            if (block)
            {
                buttonRemoveKey.Enabled = false;
                buttonNewKey.Enabled = false;
                buttonKeyMinus.Enabled = false;
                buttonKeyPlus.Enabled = false;

                buttonTriggersJumpToKey.Enabled = false;
                textBoxTrigersJumpKey.Enabled = false;
                checkBoxShowMoverKeys.Enabled = false;

                buttonRemoveMoverAllKeys.Enabled = false;
                buttonMoverResetKeyTo0.Enabled = false;
                labelCurrentKey.Enabled = false;
                labelCurrentKey.Text = "0/0";




            }

            if (collisionBlock)
            {
                checkBoxDyn.Enabled = false;
                checkBoxStat.Enabled = false;
            }
            else
            {
                checkBoxDyn.Enabled = true;
                checkBoxStat.Enabled = true;
            }

        }


        [DllExport]
        public static void Trigger_UpdateKeys(int cur, int max)
        {

            OrbisNeu.objectsWin.triggerEntry.m_kf_pos = cur;
            OrbisNeu.objectsWin.triggerEntry.maxKey = max;

            OrbisNeu.objectsWin.UpdateTriggerWindow(false, false);

        }

        [DllExport]
        public static void CleanTriggerForm()
        {

            OrbisNeu.objectsWin.triggerEntry.m_kf_pos = 0;
            OrbisNeu.objectsWin.triggerEntry.maxKey = 0;
            OrbisNeu.objectsWin.triggerEntry.name = "";
            OrbisNeu.objectsWin.triggerEntry.className = "";
            OrbisNeu.objectsWin.triggerEntry.dynColl = false;
            OrbisNeu.objectsWin.triggerEntry.statColl = false;
            OrbisNeu.objectsWin.listBoxTargetList.Items.Clear();
            OrbisNeu.objectsWin.listBoxSources.Items.Clear();
            OrbisNeu.objectsWin.listBoxActionType.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.targetListAddr.Clear();
            OrbisNeu.objectsWin.triggerEntry.sourcesListAddr.Clear();

            OrbisNeu.objectsWin.labelCurrentKey.Text = "0/0";
            OrbisNeu.objectsWin.labelCurrentKey.Enabled = false;

            OrbisNeu.objectsWin.checkBoxShowMoverKeys.Enabled = false;

            OrbisNeu.objectsWin.buttonRemoveMoverAllKeys.Enabled = false;
            OrbisNeu.objectsWin.buttonMoverResetKeyTo0.Enabled = false;

            OrbisNeu.objectsWin.checkBoxDyn.Enabled = false;
            OrbisNeu.objectsWin.checkBoxStat.Enabled = false;




            OrbisNeu.objectsWin.UpdateTriggerWindow();

        }

        private void EnableTriggerWindow()
        {
            buttonRemoveKey.Enabled = true;
            buttonNewKey.Enabled = true;
            buttonKeyMinus.Enabled = true;
            buttonKeyPlus.Enabled = true;
            buttonTriggersJumpToKey.Enabled = true;
            textBoxTrigersJumpKey.Enabled = true;
            checkBoxShowMoverKeys.Enabled = true;

            labelCurrentKey.Enabled = true;

            buttonRemoveMoverAllKeys.Enabled = true;
            buttonMoverResetKeyTo0.Enabled = true;

            checkBoxDyn.Enabled = true;
            checkBoxStat.Enabled = true;
        }

        [DllExport]
        public static void SelectMoversTab()
        {
            // ConsoleEx.WriteLineRed("SelectMoversTab");
            ChangeTab(3);
        }

        [DllExport]
        public static void AddActionTypeMover()
        {
            string value = Imports.Stack_PeekString();
            OrbisNeu.objectsWin.listBoxActionType.Items.Add(value);


            if (OrbisNeu.objectsWin.listBoxActionType.Items.Count > 0)
            {
                OrbisNeu.objectsWin.listBoxActionType.SelectedIndex = 0;
            }
        }


        [DllExport]
        public static void AddTargetToList(uint addr)
        {
            string value = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.triggerEntry.targetListAddr.Add(addr);

            OrbisNeu.objectsWin.listBoxTargetList.Items.Add(value);
        }

        [DllExport]
        public static void AddSourcesToList(uint addr)
        {
            string value = Imports.Stack_PeekString();
            OrbisNeu.objectsWin.triggerEntry.sourcesListAddr.Add(addr);
            OrbisNeu.objectsWin.listBoxSources.Items.Add(value);

            //ConsoleEx.WriteLineGreen("Add Source List: " + value);
        }

        [DllExport]
        public static void CreateTriggerForm(int keyCurrent, int keyMax, int dyn, int stat)
        {
            string name = Imports.Stack_PeekString();
            string className = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.triggerEntry.m_kf_pos = keyCurrent;
            OrbisNeu.objectsWin.triggerEntry.maxKey = keyMax;
            OrbisNeu.objectsWin.triggerEntry.name = name;
            OrbisNeu.objectsWin.triggerEntry.className = className;
            OrbisNeu.objectsWin.triggerEntry.dynColl = Convert.ToBoolean(dyn);
            OrbisNeu.objectsWin.triggerEntry.statColl = Convert.ToBoolean(stat);
            OrbisNeu.objectsWin.listBoxTargetList.Items.Clear();
            OrbisNeu.objectsWin.listBoxActionType.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.targetListAddr.Clear();
            OrbisNeu.objectsWin.listBoxSources.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.sourcesListAddr.Clear();

            OrbisNeu.objectsWin.UpdateTriggerWindow();
            OrbisNeu.objectsWin.EnableTriggerWindow();
        }


        [DllExport]
        public static void CreateTriggerFormEmptyRealTrigger()
        {
            string name = Imports.Stack_PeekString();
            string className = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.triggerEntry.name = name;
            OrbisNeu.objectsWin.triggerEntry.className = className;
            OrbisNeu.objectsWin.listBoxTargetList.Items.Clear();
            OrbisNeu.objectsWin.listBoxActionType.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.targetListAddr.Clear();
            OrbisNeu.objectsWin.listBoxSources.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.sourcesListAddr.Clear();

            OrbisNeu.objectsWin.UpdateTriggerWindow(true, false);
            //OrbisNeu.objectsWin.EnableTriggerWindow();
        }

        [DllExport]
        public static void CreateTriggerFormEmpty()
        {
            string name = Imports.Stack_PeekString();
            string className = Imports.Stack_PeekString();

            OrbisNeu.objectsWin.triggerEntry.name = name;
            OrbisNeu.objectsWin.triggerEntry.className = className;
            OrbisNeu.objectsWin.listBoxTargetList.Items.Clear();
            OrbisNeu.objectsWin.listBoxActionType.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.targetListAddr.Clear();
            OrbisNeu.objectsWin.listBoxSources.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.sourcesListAddr.Clear();

            OrbisNeu.objectsWin.UpdateTriggerWindow(true, true);
            //OrbisNeu.objectsWin.EnableTriggerWindow();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            listBoxSources.Items.Clear();
            OrbisNeu.objectsWin.triggerEntry.sourcesListAddr.Clear();
            Imports.Extern_CollectTriggerSources();
        }

        private void buttonRemoveKey_Click(object sender, EventArgs e)
        {
            Imports.Extern_OnKeyRemove();

            triggerEntry.m_kf_pos = Imports.Extern_GetCurrentKey();
            triggerEntry.maxKey = Imports.Extern_GetMaxKey();

            //ConsoleEx.WriteLineRed(triggerEntry.m_kf_pos + "/" + triggerEntry.maxKey);

            UpdateTriggerWindow(false);

            Utils.PrintLogInfo("[~]: ", Localizator.Get("WIN_INFO_SHOW_ACTION_TRIGGER_CHANGED"), Color.ForestGreen);

            OrbisNeu.form.Focus();
        }

        private void buttonNewKey_Click(object sender, EventArgs e)
        {
            int mode = 0;


            if (radioButtonOverwrite.Checked)
            {
                mode = 2;
            }
            else if (radioButtonAfter.Checked)
            {
                mode = 0;
            }
            else
            if (radioButtonBefore.Checked)
            {
                mode = 1;
            }


            Imports.Extern_OnAddKey(mode);

            triggerEntry.m_kf_pos = Imports.Extern_GetCurrentKey();
            triggerEntry.maxKey = Imports.Extern_GetMaxKey();

            //ConsoleEx.WriteLineRed("CurrentKey: " + triggerEntry.m_kf_pos + "/" + triggerEntry.maxKey);
            UpdateTriggerWindow(false);


            Utils.PrintLogInfo("[~]: ", Localizator.Get("WIN_INFO_SHOW_ACTION_TRIGGER_CHANGED"), Color.ForestGreen);


            OrbisNeu.form.Focus();
        }

        private void buttonSend_Click(object sender, EventArgs e)
        {
            if (Imports.Extern_IsWorldLoaded() == 0)
            {
                return;
            }

            string name = listBoxActionType.GetItemText(listBoxActionType.SelectedItem);

            //ConsoleEx.WriteLineRed("Send trigger: action " + name);
            Imports.Extern_SendTrigger(triggerEntry.currentActionIndex);
            triggerEntry.m_kf_pos = Imports.Extern_GetCurrentKey();

            // UpdateTriggerWindow(false);


            Utils.PrintLogInfo("[~]: ", Localizator.Get("WIN_INFO_SHOW_ACTION_TRIGGER_RUN"), Color.ForestGreen);

        }

        private void listBoxSources_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index = listBoxSources.IndexFromPoint(e.Location);

            if (index != System.Windows.Forms.ListBox.NoMatches)
            {
                uint addr = triggerEntry.sourcesListAddr[index];

                try
                {
                    OrbisNeu.objTreeWin.globalTree.SelectedNode =
                    ObjTree.globalEntries[addr].node;
                }
                catch
                {
                    Utils.Error("triggetSourcesList. Can't find vob with addr: " + Utils.ToHex(addr));
                }

                Imports.Extern_SelectVob(addr);
            }

        }

        private void listBoxTargetList_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            int index = listBoxTargetList.IndexFromPoint(e.Location);

            if (index != System.Windows.Forms.ListBox.NoMatches)
            {
                uint addr = triggerEntry.targetListAddr[index];

                try
                {
                    OrbisNeu.objTreeWin.globalTree.SelectedNode =
                    ObjTree.globalEntries[addr].node;
                }
                catch
                {
                    ConsoleEx.WriteLineGreen("triggetTargetList. Can't find vob with addr: " + Utils.ToHex(addr));
                }

                Imports.Extern_SelectVob(addr);
            }
        }

        private void listBoxTargetList_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void listBoxTargetList_MouseClick(object sender, MouseEventArgs e)
        {

        }

        private void labelTriggerTargets_Click(object sender, EventArgs e)
        {

        }

        private void labelTriggersSources_Click(object sender, EventArgs e)
        {

        }

        private void listBoxSources_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void textBoxTrigersJumpKey_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && !Utils.IsNumberInput(e.KeyChar, false, false))
            {
                e.Handled = true;
            }
        }

        private void buttonTriggersJumpToKey_Click(object sender, EventArgs e)
        {
            string text = textBoxTrigersJumpKey.Text.Trim();

            if (text.Length == 0)
            {
                return;
            }

            int val = 0;

            int.TryParse(textBoxTrigersJumpKey.Text.Trim(), out val);

            Imports.Stack_PushInt(val);

            Imports.Extern_SetMoverToKey();
        }

        private void checkBoxShowMoverKeys_CheckedChanged(object sender, EventArgs e)
        {

            Imports.Stack_PushString("showMoverKeysVisually");
            Imports.Extern_SetSetting(Convert.ToInt32(checkBoxShowMoverKeys.Checked));
        }

        private void buttonRemoveMoverAllKeys_Click(object sender, EventArgs e)
        {
            Imports.Extern_RemoveAllMoverKeysWithSavePosition();

            triggerEntry.m_kf_pos = Imports.Extern_GetCurrentKey();
            triggerEntry.maxKey = Imports.Extern_GetMaxKey();

            //ConsoleEx.WriteLineRed(triggerEntry.m_kf_pos + "/" + triggerEntry.maxKey);
            Utils.PrintLogInfo("[~]: ", Localizator.Get("WIN_INFO_SHOW_ACTION_TRIGGER_CHANGED"), Color.ForestGreen);
            UpdateTriggerWindow(false);
        }

        private void buttonMoverResetKeyTo0_Click(object sender, EventArgs e)
        {
            Imports.Extern_RemoveAllMoverKeysWithSetZero();

            triggerEntry.m_kf_pos = Imports.Extern_GetCurrentKey();
            triggerEntry.maxKey = Imports.Extern_GetMaxKey();

            //ConsoleEx.WriteLineRed(triggerEntry.m_kf_pos + "/" + triggerEntry.maxKey);

            Utils.PrintLogInfo("[~]: ", Localizator.Get("WIN_INFO_SHOW_ACTION_TRIGGER_CHANGED"), Color.ForestGreen);
            UpdateTriggerWindow(false);
        }
    }
}
