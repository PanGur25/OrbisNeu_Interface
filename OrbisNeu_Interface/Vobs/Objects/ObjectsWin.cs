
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


    public partial class ObjectsWin : Form
    {
        public static RenameForm renameWin = null;
        static int selectTabBlocked = 0;
        string pathFile;


        public static bool dontUpdateNumType = false;

        public ConfirmForm formConf;

        public ObjectsWin()
        {
            InitializeComponent();
            comboBoxSearchType.SelectedIndex = 0;
            comboBoxLightVobLightQuality.SelectedIndex = 1;
            comboBoxSphereType.SelectedIndex = 0;
            numericUpDownLightVobRange.ValueChanged += lightPresetControl_ValueChanged;
            comboBoxLightVobLightQuality.SelectedIndexChanged += lightPresetControl_ValueChanged;
            textBoxLightVobColorAniFPS.TextChanged += lightPresetControl_ValueChanged;
            textBoxLightVobRangeAniFPS.TextChanged += lightPresetControl_ValueChanged;
            checkBoxLightVobColorAniSmooth.CheckedChanged += lightPresetControl_ValueChanged;
            checkBoxLightVobRangeAniSmooth.CheckedChanged += lightPresetControl_ValueChanged;
            camEntry = new CameraKeyEntry(this);
            formConf = new ConfirmForm(null);
            SpacerUnion.Common.ThemeApplier.RegisterDialog(formConf);
            spawnListData = new Dictionary<string, List<string>>();
            pathFile = Path.GetFullPath(@"../_work/tools/spawnlist_spacernet.txt");
        }

        public void Reset()
        {
            // reset conversion mode: radio -> "Old" (otherwise the "New" state
            // leaks into other search modes: field marks go to newProps, while search reads searchProps)
            dontUpdateConvertRadio = true;
            radioButtonConvertOld.Checked = true;
            // the radio handler is suppressed here: drop the conversion target
            // explicitly so "Old" stays a plain search after a location reload
            Imports.Extern_ClearConvertTarget();
            // restore the search class property tree (after "New" mode without a
            // target class it may be empty) - standard fill path + radio "Old"
            comboBoxSearchClass_SelectedIndexChanged(comboBoxSearchClass, null);
            dontUpdateConvertRadio = false;

            listBoxSearchResult.Items.Clear();
            comboBoxSearchType.SelectedIndex = 0;
            labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ":";
            UpdateLightWindow(false);
        }

        // Items, effects and models depend on the mods which are on
        public void ClearResourceLists()
        {
            listBoxItems.Items.Clear();
            listBoxParticles.Items.Clear();
            groupBoxObjItems.Text = Localizator.Get("groupBoxObjItems");
            groupBoxPFX.Text = Localizator.Get("groupBoxPFX");
            listVisualsVDF.Clear();
            listVisualsWORK.Clear();
        }

        public void UpdateLang()
        {
            //ConsoleEx.WriteLineRed("WinObj:UpdateLang");

            this.Text = Localizator.Get("WIN_OBJ_TITLE");
            tabControlObjects.TabPages[0].Text = Localizator.Get("WIN_OBJ_TAB0");
            tabControlObjects.TabPages[1].Text = Localizator.Get("WIN_OBJ_TAB1");
            tabControlObjects.TabPages[2].Text = Localizator.Get("WIN_OBJ_TAB2");
            tabControlObjects.TabPages[3].Text = Localizator.Get("WIN_OBJ_TAB3");
            tabControlObjects.TabPages[4].Text = Localizator.Get("WIN_OBJ_TAB4");
            tabControlObjects.TabPages[5].Text = Localizator.Get("WIN_OBJ_TAB5");
            tabControlObjects.TabPages[6].Text = Localizator.Get("WIN_OBJ_TAB6");
            tabControlObjects.TabPages[7].Text = Localizator.Get("WIN_OBJ_TAB7");
            tabControlObjects.TabPages[8].Text = Localizator.Get("WIN_OBJ_TAB8");

            groupBoxObjAllClasses.Text = Localizator.Get("groupBoxObjAllClasses");
            groupBoxObjPropVobs.Text = Localizator.Get("groupBoxObjPropVobs");
            labelObjAllClassesNameVob.Text = Localizator.Get("labelObjAllClassesNameVob");
            buttonAllClassesCreateVob.Text = Localizator.Get("buttonAllClassesCreateVob");
            checkBoxDynStat.Text = Localizator.Get("checkBoxDynStat");
            checkBoxStaStat.Text = Localizator.Get("checkBoxStaStat");
            labelAllModels.Text = Localizator.Get("WIN_OBJ_ALLMODELS");
            labelSearchVisual.Text = Localizator.Get("WIN_OBJ_ALLMODELS");
            checkBoxShowPreview.Text = Localizator.Get("checkBoxShowPreview");
            checkBoxSearchOnly3DS.Text = Localizator.Get("checkBoxSearchOnly3DS");
            buttonAllClassesClear.Text = Localizator.Get("buttonAllClassesClear");

            groupBoxObjItems.Text = Localizator.Get("groupBoxObjItems");
            buttonItemsCreate.Text = Localizator.Get("buttonItemsCreate");
            buttonItemsCreateReg.Text = Localizator.Get("buttonItemsCreate");
            buttonAddContainer.Text = Localizator.Get("buttonAddContainer");
            groupBoxItemsCont.Text = Localizator.Get("groupBoxItemsCont");
            checkBoxItemShow.Text = Localizator.Get("checkBoxItemShow");
            labelItemsEditContCount.Text = Localizator.Get("labelItemsEditContCount");
            labelItemsAllItems.Text = Localizator.Get("labelItemsAllItems");
            labelItemsFindReg.Text = Localizator.Get("labelItemsFindReg");

            groupBoxPFX.Text = Localizator.Get("groupBoxPFX");
            buttonParticles.Text = Localizator.Get("buttonParticles");
            buttonCreatePFXReg.Text = Localizator.Get("buttonParticles");
            checkBoxShowPFXPreview.Text = Localizator.Get("checkBoxShowPFXPreview");
            checkBoxAddPFX.Text = Localizator.Get("checkBoxAddPFX");
            labelAllPfx.Text = Localizator.Get("labelAllPfx");
            labelSearchRegPFx.Text = Localizator.Get("labelItemsFindReg");



            labelFindVisualArchive.Text = Localizator.Get("labelFindVisualArchive");


            groupBoxTriggersVob.Text = Localizator.Get("groupBoxTriggersVob");
            groupBoxTriggersKeys.Text = Localizator.Get("groupBoxTriggersKeys");
            buttonSendTrigger.Text = Localizator.Get("buttonSendTrigger");
            buttonTriggerCollectSources.Text = Localizator.Get("buttonTriggerCollectSources");
            buttonNewKey.Text = Localizator.Get("buttonNewKey");
            buttonRemoveKey.Text = Localizator.Get("buttonRemoveKey");

            buttonRemoveMoverAllKeys.Text = Localizator.Get("buttonRemoveMoverAllKeys");
            buttonMoverResetKeyTo0.Text = Localizator.Get("buttonMoverResetKeyTo0");


            buttonTriggersJumpToKey.Text = Localizator.Get("Trigget_BTN_JUMPTOKEY");
            labelTriggerName.Text = Localizator.Get("labelTriggerName");
            labelTriggerCollision.Text = Localizator.Get("labelTriggerCollision");
            checkBoxDyn.Text = Localizator.Get("checkBoxDyn");
            checkBoxStat.Text = Localizator.Get("checkBoxStat");
            radioButtonOverwrite.Text = Localizator.Get("radioButtonOverwrite");
            labelTriggerInsert.Text = Localizator.Get("labelTriggerInsert");
            radioButtonAfter.Text = Localizator.Get("radioButtonAfter");
            radioButtonBefore.Text = Localizator.Get("radioButtonBefore");
            labelTriggerTargets.Text = Localizator.Get("labelTriggerTargets");
            labelTriggersSources.Text = Localizator.Get("labelTriggersSources");
            checkBoxShowMoverKeys.Text = Localizator.Get("checkBoxShowMoverKeys");


            groupBoxWPFP.Text = Localizator.Get("groupBoxWPFP");
            labelNameWPMandatory.Text = Localizator.Get("labelNameWPMandatory");
            labelFreepointMandatory.Text = Localizator.Get("labelFreepointMandatory");
            checkBoxWayNet.Text = Localizator.Get("checkBoxWayNet");
            checkBoxWPAutoName.Text = Localizator.Get("checkBoxWPAutoName");
            checkBoxFPGround.Text = Localizator.Get("checkBoxFPGround");
            checkBoxAutoNameFP.Text = Localizator.Get("checkBoxAutoNameFP");
            buttonWPCreate.Text = Localizator.Get("buttonWPCreate");
            buttonConnectWp.Text = Localizator.Get("buttonConnectWp");
            buttonDisconnectWP.Text = Localizator.Get("buttonDisconnectWP");
            buttonFPCreate.Text = Localizator.Get("buttonFPCreate");



            groupBoxSearchClasses.Text = Localizator.Get("all_vobs_classes");
            checkBoxSearchDerived.Text = Localizator.Get("search_derived");
            checkBoxSearchHasChildren.Text = Localizator.Get("checkBoxSearchHasChildren");
            checkBoxMatchNames.Text = Localizator.Get("checkBoxMatchNames");
            checkBoxSearchItem.Text = Localizator.Get("checkBoxSearchItem");




            checkBoxSearchInRadius.Text = Localizator.Get("checkBoxSearchInRadius");
            checkBoxSearchUseRegex.Text = Localizator.Get("search_use_regex");
            buttonSearchVobsDo.Text = Localizator.Get("VOB_SEARCH_TYPE0");
            buttonSearchVobsReset.Text = Localizator.Get("BTN_RESET");

            labelSearchResult.Text = Localizator.Get("vobs_found_amount") + ":";


            comboBoxSearchType.Items.Clear();
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE0"));
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE1"));
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE2"));
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE3"));
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE_DYNAMIC"));
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE_SINGLE_WP"));
            comboBoxSearchType.Items.Add(Localizator.Get("VOB_SEARCH_TYPE_RENAME")); //index 6
            comboBoxSearchType.SelectedIndex = 0;

            radioButtonConvertOld.Text = Localizator.Get("VOB_SEARCH_CONVERT_RADIO0");
            radioButtonConvertNew.Text = Localizator.Get("VOB_SEARCH_CONVERT_RADIO1");

            labelRenameVob.Text = Localizator.Get("labelRenameVob");

            groupBoxItemsLocator.Text = Localizator.Get("groupBoxItemsLocator");
            checkBoxLocatorEnabled.Text = Localizator.Get("checkBoxLocatorEnabled");
            checkBoxLocatorOnlySusp.Text = Localizator.Get("checkBoxLocatorOnlySusp");
            comboBoxLocatorItemType.Items[0] = Localizator.Get("VOBLIST_TYPE_ANY");

            checkBoxLocatorByName.Text = Localizator.Get("checkBoxLocatorByName");
            labelItemLocatorRadius.Text = Localizator.Get("labelItemLocatorRadius") + trackBarLocatorRad.Value;




            // camera
            groupBoxCameraNew.Text = Localizator.Get("groupBoxCameraNew");
            labelCamNewName.Text = Localizator.Get("FORM_COMMON_NAME");
            buttonCamInsert.Text = Localizator.Get("FORM_COMMON_CREATE");


            groupBoxCamKeys.Text = Localizator.Get("groupBoxCamKeys");
            buttonCamSpline.Text = Localizator.Get("buttonCamSpline");
            buttonCamTargetSpline.Text = Localizator.Get("buttonCamTargetSpline");


            groupBoxCamSettings.Text = Localizator.Get("groupBoxCamSettings");
            labelCamTimeSec.Text = Localizator.Get("labelCamTimeSec");
            checkBoxCameraHide.Text = Localizator.Get("checkBoxCameraHide");
            checkBoxAutoRenameKeys.Text = Localizator.Get("WIN_CAMERA_AUTO_RENAME");

            if (camEntry.cameraRun)
            {
                buttonCamPlay.Text = Localizator.Get("WIN_CAMERA_STOP");
            }
            else
            {
                buttonCamPlay.Text = Localizator.Get("WIN_CAMERA_START");
            }

            labelCamGotoKey.Text = Localizator.Get("labelCamGotoKey");

            contextMenuStripCam.Items[0].Text = Localizator.Get("FORM_COMMON_DELETE");
            contextMenuStripCam.Items[1].Text = Localizator.Get("FORM_CAMERA_INSERT_KEY_HERE");

            contextMenuStripCamTarget.Items[0].Text = Localizator.Get("FORM_COMMON_DELETE");
            contextMenuStripCamTarget.Items[1].Text = Localizator.Get("FORM_CAMERA_INSERT_KEY_HERE");

            // light
            groupBoxLightPresetProperties.Text = Localizator.Get("groupBoxLightPresetProperties");
            labelLightPresetName.Text = Localizator.Get("labelLightPresetName");
            buttonNewLightPreset.Text = Localizator.Get("buttonNewLightPreset");
            buttonDeleteSelectedLightPreset.Text = Localizator.Get("buttonDeleteSelectedLightPreset");
            buttonSaveLightPresets.Text = Localizator.Get("buttonSaveLightPresets");
            buttonUpdateLightPresetOnLightVobs.Text = Localizator.Get("buttonUpdateLightPresetOnLightVobs");
            buttonUpdateLightPresetFromLightVob.Text = Localizator.Get("buttonUpdateLightPresetFromVob");
            buttonUsePresetOnLightVob.Text = Localizator.Get("buttonUsePresetOnLightVob");
            groupBoxLightSelected.Text = Localizator.Get("groupBoxLightSelected_Preset");
            labelLightVobName.Text = Localizator.Get("labelLightVobName");
            groupBoxLightType.Text = Localizator.Get("groupBoxLightType");
            checkBoxShowLightVobRadius.Text = Localizator.Get("checkBoxShowLightVobRadius");
            checkBoxLightVobInstantCompile.Text = Localizator.Get("checkBoxLightVobInstantCompile");
            buttonCreateLightVob.Text = Localizator.Get("buttonCreateLightVob");
            buttonApplyChangesLight.Text = Localizator.Get("BTN_APPLY");
            radioButtonLightVobStatic.Text = Localizator.Get("radioButtonLightVobStatic");
            radioButtonLightVobDynamic.Text = Localizator.Get("radioButtonLightVobDynamic");
            groupBoxLightColorProperties.Text = Localizator.Get("groupBoxLightColorProperties");
            groupBoxLightRangeProperties.Text = Localizator.Get("groupBoxLightRangeProperties");
            buttonMoveLightPresetColorUp.Text = Localizator.Get("BTN_UP");
            buttonMoveLightPresetColorDown.Text = Localizator.Get("BTN_DOWN");
            buttonMoveLightPresetRangeAniScaleUp.Text = Localizator.Get("BTN_UP");
            buttonMoveLightPresetRangeAniScaleDown.Text = Localizator.Get("BTN_DOWN");


            labelSpawnLocations.Text = Localizator.Get("WIN_SPAWN_PRESETS") + ":";
            labelScriptFunction.Text = Localizator.Get("WIN_SPAWN_SCRIPT_FUNCTIONS");
            labelSpawnShowRadius.Text = Localizator.Get("WIN_SPAWN_LABEL_RADIUS");
            groupBoxLocations.Text = Localizator.Get("WIN_SPAWN_PRESETS");
            groupBoxFunctions.Text = Localizator.Get("WIN_SPAWN_GROUPBOX_FUNCTIONS");

            buttonSpawnSetRadius.Text = Localizator.Get("WIN_SPAWN_BUTTON_RADIUS");
            buttonSpawnClear.Text = Localizator.Get("WIN_SPAWN_BUTTON_CLEAR");
            buttonSpawnDo.Text = Localizator.Get("WIN_SPAWN_BUTTON_SHOW");

            buttonLocationSpawnNew.Text = Localizator.Get("WIN_VOBCATALOG_BTN_ELEM_ADD");
            buttonLocationRename.Text = Localizator.Get("buttonMacrosRenameCurrent");
            buttonLocationDelete.Text = Localizator.Get("WIN_VOBCATALOG_BTN_ELEM_REMOVE");
            buttonFuncAdd.Text = Localizator.Get("WIN_SPAWN_ADD_NEW_FUNCTION");
            buttonFuncDelete.Text = Localizator.Get("WIN_VOBCATALOG_BTN_ELEM_REMOVE");
            buttonSpawnSaveBase.Text = Localizator.Get("WIN_SPAWN_SAVE_FILE");


            //comboBoxSphereType.Items[0] = Localizator.Get("OPTION_CHECK_NONE");
            comboBoxSphereType.Items[1] = Localizator.Get("LIGHT_EDITOR_SPHERE_TYPE_ORBITS");
            comboBoxSphereType.Items[2] = Localizator.Get("LIGHT_EDITOR_SPHERE_TYPE_SPHERE");


            checkBoxIgnorePreset.Text = Localizator.Get("checkBoxIgnorePreset");

        }


        public void OnClose()
        {
            Imports.Extern_Light_SavePresets();
        }

        public void LoadSettings()
        {
            Imports.Stack_PushString("showModelPreview");
            checkBoxShowPreview.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("searchOnly3DS");
            checkBoxSearchOnly3DS.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("addWPToNet");
            checkBoxWayNet.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("addWPAutoName");
            checkBoxWPAutoName.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("downFPToGround");
            checkBoxFPGround.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("addFPAutoName");
            checkBoxAutoNameFP.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("itemLocatorEnabled");
            checkBoxLocatorEnabled.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("itemLocatorOnlySusp");
            checkBoxLocatorOnlySusp.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("itemLocatorOnlyByName");
            checkBoxLocatorByName.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("itemLocatorRadius");
            trackBarLocatorRad.Value = Imports.Extern_GetSetting();


            Imports.Stack_PushString("bIgnoreLightPresetIfVobSelected");
            checkBoxIgnorePreset.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            GetVdfArchivesList();

            comboBoxLocatorItemType.SelectedIndex = 0;

            Imports.Stack_PushString("showLightRadiusVob");
            OrbisNeu.objectsWin.checkBoxShowLightVobRadius.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());


            Imports.Stack_PushString("showMoverKeysVisually");
            checkBoxShowMoverKeys.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());



            Imports.Stack_PushString("showSpawnListRadius");
            textBoxSpawnSetRad.Text = Imports.Extern_GetSetting().ToString();




            Imports.Stack_PushString("sphereWireColorR");
            int r = Imports.Extern_GetSetting();

            Imports.Stack_PushString("sphereWireColorG");
            int g = Imports.Extern_GetSetting();

            Imports.Stack_PushString("sphereWireColorB");
            int b = Imports.Extern_GetSetting();

            panelColor.BackColor = Color.FromArgb(r, g, b);



            Imports.Stack_PushString("bDrawRadiusValue");
            checkBoxShowLightRadiusAsText.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

            Imports.Stack_PushString("sphereDrawMode");
            comboBoxSphereType.SelectedIndex = Convert.ToInt32(Imports.Extern_GetSetting());


            Imports.Stack_PushString("bCameraAutoRenameKeys");
            OrbisNeu.objectsWin.checkBoxAutoRenameKeys.Checked = Convert.ToBoolean(Imports.Extern_GetSetting());

        }

        private void ParticleWin_FormClosing(object sender, FormClosingEventArgs e)
        {
            this.Hide();
            e.Cancel = true;
            OrbisNeu.form.SetIconActive("object", false);
        }

        private void label10_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        public static void ChangeTab(int num)
        {
            if (selectTabBlocked > 0)
            {
                selectTabBlocked--;
                return;
            }

            if (OrbisNeu.objectsWin.tabControlObjects.SelectedIndex != num)
            {
                OrbisNeu.objectsWin.tabControlObjects.SelectedIndex = num;
            }

        }

        private void ParticleWin_Shown(object sender, EventArgs e)
        {
            //listBoxActionType.SelectedIndex = 0;

            this.treeViewSearchClass.ImageList = OrbisNeu.objTreeWin.imageListObjects;
            InitCameraTab();

            LoadSpawnFile();
            Application.DoEvents();
        }

        private void tabControlObjects_SelectedIndexChanged(object sender, EventArgs e)
        {
            TabControl tab = sender as TabControl;

            if (tab.SelectedIndex != 0)
            {
                string visual = "";

                Imports.Stack_PushString(visual);
                Imports.Extern_RenderSelectedVob();

                //UnionNET.form.Focus();
            }


            if (tab.SelectedIndex != 1)
            {

                Imports.Extern_KillPreviewItem();
                //UnionNET.form.Focus();
            }


            if (tab.SelectedIndex != 2)
            {

                Imports.Extern_KillPFX();
                //UnionNET.form.Focus();
            }
        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void ObjectsWin_FormClosed(object sender, FormClosedEventArgs e)
        {
            
        }

        public static DialogResult ShowInputDialog(ref string text, IWin32Window owner)
        {
            Form prompt = new Form();
            prompt.ShowIcon = false;
            prompt.MinimizeBox = false;
            prompt.MaximizeBox = false;
            prompt.FormBorderStyle = FormBorderStyle.FixedSingle;
            prompt.StartPosition = FormStartPosition.CenterScreen;
            prompt.Width = 225;
            prompt.Height = 122;
            prompt.Text = Localizator.Get("WIN_INPUT");

            TextBox inputBox = new TextBox() { Text = text, Left = 10, Top = 27, Width = 200 };
            prompt.Controls.Add(inputBox);

            Button buttonOK = new Button() { Text = "OK", Left = 10, Top = 60, Width = 75 };
            buttonOK.Click += (sender, e) => {
                prompt.DialogResult = DialogResult.OK;
                prompt.Close();
            };
            prompt.Controls.Add(buttonOK);
            prompt.AcceptButton = buttonOK;

            Button buttonCancel = new Button() { Text = Localizator.Get("WIN_CANCEL_BUTTON"), Left = 95, Top = 60, Width = 75 };
            buttonCancel.Click += (sender, e) => {
                prompt.DialogResult = DialogResult.Cancel;
                prompt.Close();
            };
            prompt.Controls.Add(buttonCancel);

            DialogResult result = prompt.ShowDialog(owner);
            text = inputBox.Text;

            return result;
        }
    }
}
