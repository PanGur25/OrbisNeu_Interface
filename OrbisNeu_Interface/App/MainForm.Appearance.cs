using SpacerUnion.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace SpacerUnion
{
    // Language, font, size of the icons and place of the windows
    public partial class MainForm
    {
        public Font mainUIFont = null;
        public float scaleIconsSize = 1.0f;

        // applied after the language has been loaded
        public void UpdateLangAfter()
        {
            //ConsoleEx.WriteLineRed("Main:UpdateLangAfter");

            OrbisNeu.objectsWin.SetHintWPFP();

        }
        public void UpdateLang()
        {
            multiSelectionWindow.UpdateLanguage();
            ToolStripMenuFile.Text = Localizator.Get("MENU_TOP_FILE");
            toolStripMenuResetWorld.Text = Localizator.Get("MENU_TOP_RESET");
            exitToolStripMenuItem.Text = Localizator.Get("MENU_TOP_EXIT");
            languageToolStripMenuItem.Text = Localizator.Get("MENU_TOP_LANG");


            toolStripMenuHelp.Text = Localizator.Get("MENU_TOP_HELP");
            toolStripMenuItemSettings.Text = Localizator.Get("MENU_TOP_SETTINGS");
            mainToolStripMenuItem.Text = Localizator.Get("MENU_TOP_SETTINGS_MAIN");
            ToolStripMenuWorld.Text = Localizator.Get("MENU_TOP_WORLD");
            ToolStripMenuView.Text = Localizator.Get("MENU_TOP_VIEW");

            openZENToolStripMenuItem.Text = Localizator.Get("MENU_TOP_OPENZEN");
            toolStripMenuOpenMESH.Text = Localizator.Get("MENU_TOP_MESH");
            toolStripMenuItemMerge.Text = Localizator.Get("MENU_TOP_MERGE");
            toolStripMenuItemMergeMesh.Text = Localizator.Get("MENU_TOP_MERGEMESH");
            saveZenToolStripMenuItem.Text = Localizator.Get("MENU_TOP_SAVEZEN");
            saveUncZenToolStrip.Text = Localizator.Get("MENU_TOP_SAVEZENUNC");
            toolStripMenuExtractMesh.Text = Localizator.Get("MENU_TOP_SAVEMESH");
            aboutToolStripMenuItem.Text = Localizator.Get("MENU_TOP_ABOUT");


            showToolStripMenuItem.Text = Localizator.Get("MENU_TOP_VIEW_SHOW");

            WinPosMenu.Text = Localizator.Get("MENU_TOP_WIN_POS");
            resetWinAction.Text = Localizator.Get("MENU_TOP_WIN_POS_RESET");
            preset1ToolStripMenuItem.Text = Localizator.Get("MENU_TOP_WIN_POS_PRESET_1");
            preset2ToolStripMenuItem.Text = Localizator.Get("MENU_TOP_WIN_POS_PRESET_2");

            changeFontToolStripMenuItem.Text = Localizator.Get("changeFontToolStripMenuItem");
            setFontUIToolStripMenuItem.Text = Localizator.Get("setFontUIToolStripMenuItem");
            resetDefaultToolStripMenuItem.Text = Localizator.Get("resetDefaultToolStripMenuItem");

            changeIconsScaleToolStripMenuItem.Text = Localizator.Get("TOP_MENU_CHANGE_ICONS_SCALE");
            setDefault10ToolStripMenuItem.Text = Localizator.Get("TOP_MENU_CHANGE_ICONS_DEFAULT");


            toolStripMenuItem5.Text = Localizator.Get("MENU_TOP_VIEW_VOBS");
            toolStripMenuItem6.Text = Localizator.Get("MENU_TOP_VIEW_WAYNET");
            toolStripMenuItem7.Text = Localizator.Get("MENU_TOP_VIEW_HELPER");


            compileLightToolStrip.Text = Localizator.Get("MENU_TOP_COMPILE_LIGHT");
            compileWorldToolStrip.Text = Localizator.Get("MENU_TOP_COMPILE_WORLD");
            cameraCoordsToolStrip.Text = Localizator.Get("MENU_TOP_CAM");
            toolStripMenuOpenLast.Text = Localizator.Get("MENU_TOP_OPEN_RECENT");
            jumpTo000ToolStripMenuItem.Text = Localizator.Get("MENU_TOP_CAM_ZERO");
            enterCoordsToolStripMenuItem.Text = Localizator.Get("MENU_TOP_CAM_COORDS");
            dayTimeToolStrip.Text = Localizator.Get("MENU_TOP_DAYTIME");
            ToolStripMenuTimeMorning.Text = Localizator.Get("MENU_TOP_MORN");
            ToolStripMenuTimeDay.Text = Localizator.Get("MENU_TOP_NOON");
            ToolStripMenuTimeEvening.Text = Localizator.Get("MENU_TOP_AFTERNOON");
            ToolStripMenuTimeNight.Text = Localizator.Get("MENU_TOP_NIGHT");
            analyseWaynetToolStripMenuItem.Text = Localizator.Get("MENU_TOP_ANALYSE_WAYNET");
            playHeroToolStrip.Text = Localizator.Get("MENU_TOP_PLAY_THE_GAME");
            playFromCameraToolStrip.Text = Localizator.Get("MENU_TOP_PLAY_FROM_CAMERA");

            stripSpecialFunctions.Text = Localizator.Get("MENU_TOP_SPECIAL_FUNCS");
            stripSpecialFormVobsVisuals.Text = Localizator.Get("MENU_TOP_CREATE_VOB_VISUALS_LIST");

            keyBindsToolStripMenuItem.Text = Localizator.Get("MENU_TOP_KEYSBINDS");


            toolStripButtonInfo.Text = Localizator.Get("MENU_TOP_HOVER_WININFO");
            toolStripButtonBig.Text = Localizator.Get("MENU_TOP_HOVER_WINOBJ");
            toolStripButtonSound.Text = Localizator.Get("MENU_TOP_HOVER_WINSOUND");
            toolStripButtonTree.Text = Localizator.Get("MENU_TOP_HOVER_WINTREE");
            toolStripButtonProps.Text = Localizator.Get("MENU_TOP_HOVER_WINPROPS");
            toolStripButtonVobCont.Text = Localizator.Get("MENU_TOP_HOVER_WINVOBLIST");

            toolStripButtonVobs.Text = Localizator.Get("MENU_TOP_VIEW_VOBS");
            toolStripButtonWaynet.Text = Localizator.Get("MENU_TOP_VIEW_WAYNET");
            toolStripButtonHelpVobs.Text = Localizator.Get("MENU_TOP_VIEW_HELPER");
            
            toolStripButtonBBox.Text = Localizator.Get("MENU_TOP_VIEW_BBOX");
            toolStripButtonInvisible.Text = Localizator.Get("MENU_TOP_VIEW_INVIS");
            toolStripButtonMaterial.Text = Localizator.Get("MENU_TOP_VIEW_POLYGON");
            toolStripButtonGrass.Text = Localizator.Get("MENU_TOP_VIEW_GRASS");
            toolStripButtonMulti.Text = Localizator.Get("MENU_TOP_VIEW_MULTI");

            toolStripButtonMacros.Text = Localizator.Get("WIN_MACROSES");
            toolStripButtonFilter.Text = Localizator.Get("WIN_MATFILTER_FILTER_TITLE");
            toolStripVobVisualInfo.Text = Localizator.Get("WIN_TOOLTIP_VISUAL_INFO");

            toolStripButtonNoGrass.Text = Localizator.Get("WIN_TOOLTIP_NOGRASS");
            toolStripButtonPfxEditor.Text = Localizator.Get("PFX_EDITOR_TITLE");
            toolStripButtonErrorReport.Text = Localizator.Get("ERROR_REPORT_TITLE");
            toolStripButtonCatalog.Text = Localizator.Get("WIN_VOBCATALOG_TITLE");
            toolStripButtonGizmo.Text = Localizator.Get("WIN_TOOLTIP_GIZMO");

            freezeTimeToolStripMenuItem.Text = Localizator.Get("MENU_TOP_VIEW_FREEZETIME");

            renderModeToolStripMenuItem.Text = Localizator.Get("MENU_TOP_VIEW_RENDERMODE");


            toolStripButtonMaterial.ToolTipText = toolStripButtonMaterial.Text;
            toolStripButtonGrass.ToolTipText = toolStripButtonGrass.Text;
            toolStripButtonMulti.ToolTipText = toolStripButtonMulti.Text;
            toolStripButtonCatalog.ToolTipText = toolStripButtonCatalog.Text;
            toolStripButtonErrorReport.ToolTipText = toolStripButtonErrorReport.Text;


            rainToolStripMenuItem.Text = Localizator.Get("MENU_TOP_RAIN_COMMON");
            stopRainToolStripMenuItem.Text = Localizator.Get("MENU_TOP_RAIN_STOP");
            startRainsmoothlyToolStripMenuItem.Text = Localizator.Get("MENU_TOP_RAIN_START_SMOOTHLY");
            startRainfullyToolStripMenuItem.Text = Localizator.Get("MENU_TOP_RAIN_START_FULLY");

            if (OrbisNeu.isInit)
            {
                this.UpdateLangAfter();
            }

            
        }

        private void ukrainianToolStrip_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.Language = (int)LangEnum.UA;
            Properties.Settings.Default.Save();

            Localizator.SetLanguage(LangEnum.UA);
            Localizator.UpdateInterface();
        }

        private void englishToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.Language = (int)LangEnum.EN;
            Properties.Settings.Default.Save();

            Localizator.SetLanguage(LangEnum.EN);
            Localizator.UpdateInterface();
        }

        private void deutscheToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.Language = (int)LangEnum.DE;
            Properties.Settings.Default.Save();

            Localizator.SetLanguage(LangEnum.DE);
            Localizator.UpdateInterface();
        }

        private void polskiToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.Language = (int)LangEnum.PL;
            Properties.Settings.Default.Save();

            Localizator.SetLanguage(LangEnum.PL);
            Localizator.UpdateInterface();
        }

        private void czechToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Properties.Settings.Default.Language = (int)LangEnum.CZ;
            Properties.Settings.Default.Save();

            Localizator.SetLanguage(LangEnum.CZ);
            Localizator.UpdateInterface();
        }

        private void resetWinPos_Click(object sender, EventArgs e)
        {

            

            
        }

        private void resetWindowsPositionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DialogResult res = MessageBox.Show(Localizator.Get("askSure"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

            if (res == DialogResult.OK)
            {

                OrbisNeu.objTreeWin.Location = new Point(0, 300);
                OrbisNeu.objectsWin.Location = new Point(0, 300);
                OrbisNeu.vobList.Location = new Point(0, 300);
                OrbisNeu.infoWin.Location = new Point(0, 300);
                OrbisNeu.propWin.Location = new Point(0, 300);
                OrbisNeu.grassWin.Location = new Point(0, 300);
                OrbisNeu.macrosWin.Location = new Point(200, 300);
                OrbisNeu.matFilterWin.Location = new Point(200, 300);

            }
        }

        private void preset1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DialogResult res = MessageBox.Show(Localizator.Get("askSure"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);


            if (res == DialogResult.OK)
            {
               

                


                OrbisNeu.objTreeWin.Show();
                OrbisNeu.objectsWin.Show();
                OrbisNeu.vobList.Show();
                OrbisNeu.infoWin.Show();
                OrbisNeu.propWin.Show();
                OrbisNeu.macrosWin.Show();
                OrbisNeu.matFilterWin.Show();
                

                OrbisNeu.objTreeWin.Location = new Point(1510, 550);
                OrbisNeu.objectsWin.Location = new Point(0, 622);
                OrbisNeu.vobList.Location = new Point(570, 670);
                OrbisNeu.infoWin.Location = new Point(890, 655);
                OrbisNeu.propWin.Location = new Point(1572, 28);
                OrbisNeu.grassWin.Location = new Point(1079, 603);
                OrbisNeu.macrosWin.Location = new Point(200, 300);
                OrbisNeu.matFilterWin.Location = new Point(200, 300);
                
            }
        }

        private void preset2QuadHDToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DialogResult res = MessageBox.Show(Localizator.Get("askSure"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);


            if (res == DialogResult.OK)
            {

                OrbisNeu.objTreeWin.Show();
                OrbisNeu.objectsWin.Show();
                OrbisNeu.vobList.Show();
                OrbisNeu.infoWin.Show();
                OrbisNeu.propWin.Show();
                OrbisNeu.macrosWin.Show();
                OrbisNeu.matFilterWin.Show();


                OrbisNeu.objTreeWin.Location = new Point(2159, 551);
                OrbisNeu.objectsWin.Location = new Point(2, 963);
                OrbisNeu.vobList.Location = new Point(645, 1028);
                OrbisNeu.infoWin.Location = new Point(957, 1002);
                OrbisNeu.propWin.Location = new Point(2212, 28);
                OrbisNeu.grassWin.Location = new Point(1079, 603);
                OrbisNeu.macrosWin.Location = new Point(200, 300);
                OrbisNeu.matFilterWin.Location = new Point(200, 300);
            }
        }

        private void setFontUIToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FontDialog fontDialogSelect = new FontDialog();

            if (mainUIFont != null)
            {
                fontDialogSelect.Font = mainUIFont;
            }
            else
            {
                fontDialogSelect.Font = this.Font;
            }

           

            if (fontDialogSelect.ShowDialog(this) == DialogResult.OK)
            {

                mainUIFont = fontDialogSelect.Font;

                if (mainUIFont != null)
                {
                    UpdateFontUI(mainUIFont);
                }
            }
        }

        public void UpdateFontUI(Font font)
        {
            this.Font = font;
            this.menuStripTopMain.Font = font;
            this.mainUIFont = font;


            //set default menu when using default font
            if (font.Size == 8.25f && font.Name == "Microsoft Sans Serif")
            {
                var menuFont = new Font("Segoe UI", 9.00f, FontStyle.Regular);
                this.menuStripTopMain.Font = menuFont;
            }
            

            OrbisNeu.objectsWin.Font = font;
            OrbisNeu.objTreeWin.Font = font;
            OrbisNeu.infoWin.Font = font;
            OrbisNeu.propWin.Font = font;
            OrbisNeu.macrosWin.Font = font;
            OrbisNeu.matFilterWin.Font = font;
            OrbisNeu.settingsMain.Font = font;
            OrbisNeu.soundWin.Font = font;
            OrbisNeu.vobList.Font = font;
            OrbisNeu.grassWin.Font = font;
            OrbisNeu.keysWin.Font = font;
            OrbisNeu.comLightWin.Font = font;
            OrbisNeu.compWorldWin.Font = font;
            OrbisNeu.errorForm.Font = font;
            OrbisNeu.uvForm.Font = font;

            OrbisNeu.vobCatForm.Font = font;
            OrbisNeu.vobCatForm.formConf.Font = font;
            OrbisNeu.vobCatForm.moveForm.Font = font;

            OrbisNeu.pfxWin.Font = font;
            OrbisNeu.pfxWin.OnFontUpdate();

            
            



            SaveFontToSettings();
        }

        private void resetDefaultToolStripMenuItem_Click(object sender, EventArgs e)
        {
            //Microsoft Sans Serif; 8,25pt
            var font = new Font("Microsoft Sans Serif", 8.25f, FontStyle.Regular);
            var menuFont = new Font("Segoe UI", 9.00f, FontStyle.Regular);

            UpdateFontUI(font);
            this.menuStripTopMain.Font = menuFont;


            SaveFontToSettings();
        }

        public void SaveFontToSettings()
        {
            TypeConverter converter = TypeDescriptor.GetConverter(typeof(Font));

            string fontString = converter.ConvertToString(this.Font);
            Properties.Settings.Default.MainFont = fontString;
        }

        private void setDefault10ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            scaleIconsSize = 1.0f;
            UpdateIconsSize(scaleIconsSize, true);
        }

        public void UpdateIconsSize(float size, bool setDefault)
        {
            if (setDefault)
            {
                toolStripTop.AutoSize = false;
                toolStripTop.ImageScalingSize = new Size(16, 16);
                toolStripTop.AutoSize = true;

            }
            else
            {
                int sizeIcon = (int)(Math.Ceiling(16 * size));

                toolStripTop.AutoSize = false;
                toolStripTop.ImageScalingSize = new Size(sizeIcon, sizeIcon);
                toolStripTop.AutoSize = true;
            }

            // drawn anew for this size: a stretched picture would be blurred
            toolStripButtonGizmo.Image = GizmoIcon.Create(toolStripTop.ImageScalingSize.Height, Color.Black);

            Properties.Settings.Default.IconsUIScale = size;

            toolStripTop.Refresh();
        }

        private void toolStripTextBoxScaleIconsUI_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)13)
            {
                var text = toolStripTextBoxScaleIconsUI.Text.Trim();

                text = text.Replace(',', '.');


                for (int i = 0; i < text.Length; i++)
                {
                    if (!Utils.IsNumberInput(text[i], true, false))
                    {
                        MessageBox.Show(Localizator.Get("FORM_ENTER_BAD_STRING_INPUT"));
                        return;
                    }
                }


                float number = float.Parse(text, CultureInfo.InvariantCulture);

                //MessageBox.Show(number.ToString());

                if (number >= 1.0)
                {
                    scaleIconsSize = number;
                    UpdateIconsSize(scaleIconsSize, false);
                }
            }
        }

        private void toolStripTextBoxScaleIconsUI_Click(object sender, EventArgs e)
        {

        }
    }
}
