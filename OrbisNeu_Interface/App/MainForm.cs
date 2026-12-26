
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

   
    public partial class MainForm : Form
    {
        public Form renderTarget = null;
        public string currentWorldName = "";
        public bool meshOpenFirst = false;
        public string locationName;

        private System.Windows.Forms.Timer timerStatusBar;

        internal bool IsMultiSelectionMode
        {
            get { return toolStripButtonMulti.Checked; }
        }


        private GroupSelectionForm multiSelectionWindow;
        private System.Windows.Forms.Timer multiSelectionTimer;
        private bool groupWindowActive;

        private void InitializeMultiSelectionWindow()
        {
            multiSelectionWindow=new GroupSelectionForm(this);
            if(OrbisNeu.windowsList!=null)OrbisNeu.windowsList.Add(multiSelectionWindow);
            ThemeApplier.RegisterDialog(multiSelectionWindow);
            multiSelectionTimer=new System.Windows.Forms.Timer {Interval=200};
            multiSelectionTimer.Tick+=(s,e)=>RefreshMultiSelectionWindow();
            multiSelectionTimer.Start();
            FormClosed+=(s,e)=> {
                multiSelectionTimer.Stop();multiSelectionTimer.Dispose();multiSelectionWindow.Dispose();
            };
        }

        /// <summary>Leave group mode while retaining the reusable tool window and restoring tree drawing.</summary>
        internal void LeaveGroupSelection()
        {
            toolStripButtonMulti.Checked=false;
            Imports.Stack_PushString("bToggleWorkMode");
            Imports.Extern_SetSetting(0);
            multiSelectionWindow.Hide();
            groupWindowActive=false;
            if(OrbisNeu.objTreeWin!=null)OrbisNeu.objTreeWin.RefreshMultiSelection(false);
        }

        /// <summary>Native callback: 1 blocks group viewport input over UI/fields, 0 permits it.</summary>
        [DllExport]
        public static int IsMultiSelectionInputBlocked()
        {
            var form=OrbisNeu.form;
            if(form==null||form.IsDisposed||form.renderTarget==null)return 1;
            if(form.multiSelectionWindow!=null&&form.multiSelectionWindow.ContainsFocus)return 1;
            if(!IsMouseOverControl(form.renderTarget))return 1;
            return IsSceneClickBlocked();
        }

        /// <summary>Synchronize the group controls and Objects tree without repeatedly taking focus.</summary>
        internal void RefreshMultiSelectionWindow()
        {
            if(multiSelectionWindow==null||IsDisposed)return;
            bool active=IsMultiSelectionMode&&!string.IsNullOrEmpty(currentWorldName);
            if(OrbisNeu.objTreeWin!=null&&!OrbisNeu.objTreeWin.IsDisposed)
                OrbisNeu.objTreeWin.RefreshMultiSelection(active);
            if(!active) {
                multiSelectionWindow.Hide();groupWindowActive=false;return;
            }
            multiSelectionWindow.RefreshState();
            // Show once per activation. Do not fight HideWindows or steal focus every timer tick.
            if(!groupWindowActive&&Visible) {
                multiSelectionWindow.Show(this);groupWindowActive=true;
            }
        }

        public enum ToggleMenuType
        {
            ToggleVobs = 0,
            ToggleWaynet,
            ToggleHelpers,
            ToggleBbox,
            ToggleInvis
        }

       
        public MainForm()
        {
            InitializeComponent();
            this.KeyPreview = true;
            InitializeMultiSelectionWindow();


            UpdateSpacerCaption("");

            timerStatusBar = new System.Windows.Forms.Timer { Interval = 1000 };
            timerStatusBar.Tick += TimerStatusBar_Tick;
            timerStatusBar.Start();
        }

        private void TimerStatusBar_Tick(object sender, EventArgs e)
        {
            if (!statusStripBottom.Visible) return;

            string world = string.IsNullOrEmpty(currentWorldName) ? "—" : currentWorldName;
            int polys = 0;
            if (!string.IsNullOrEmpty(currentWorldName))
            {
                polys = Imports.Extern_GetPolysCount();
            }
            long ramMb = Process.GetCurrentProcess().WorkingSet64 / (1024L * 1024L);

            lblStatusWorld.Text = Localizator.Get("STATUS_WORLD") + " " + world;
            lblStatusTris.Text = Localizator.Get("STATUS_TRIS") + " " + polys.ToString("N0");
            lblStatusRam.Text = Localizator.Get("STATUS_RAM") + " " + ramMb + " MB";
        }

        public void ApplyStatusBarVisibility(bool visible)
        {
            statusStripBottom.Visible = visible;
        }


        public bool IsWorldCanBeCompiled()
        {
            bool result = false;

            if (Imports.Extern_GetOption_CanCompileWorldAgain() == 1)
            {
                result = true;
            }
            else
            {
                result = Imports.Extern_IsWorldCompiled() == 1 ? false : true;
            }

            return result;
        }


        [DllExport]
        public static void GetSpacerVersion()
        {
            Imports.Stack_PushString(Constants.SPACER_VERSION);

        }

        
        

        public void UpdateSpacerCaption(string title)
        {
            currentWorldName = title;
            this.Text = "OrbisNeu (" + Constants.SPACER_VERSION + ") " + title;

            locationName = title;
        }

        public void OnClosingSpacer()
        {
            //ConsoleEx.WriteLineYellow("OnClosingSpacer");
            OrbisNeu.macrosWin.macros.OnUpdateAndSave();
            OrbisNeu.matFilterWin.OnClose();
            OrbisNeu.objectsWin.OnClose();
            OrbisNeu.vobCatForm.SaveToFile();
            OrbisNeu.objectsWin.SaveSpawnFile();
        }
        
        private void CloseApp()
        {
           

            Imports.Stack_PushString("askExitZen");


            if (currentWorldName != "" && Imports.Extern_GetSetting() == 1)
            {
                DialogResult res = MessageBox.Show(Localizator.Get("askSure"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);


                if (res == DialogResult.OK)
                {
                    OnClosingSpacer();
                    OrbisNeu.CloseApplication();
                }
            }
            else
            {
                OnClosingSpacer();
                OrbisNeu.CloseApplication();
            }
        }
        private void exitMenuItem_Click(object sender, EventArgs e)
        {
            CloseApp();
        }

        /// <summary>Thousands of objects go much faster while the list is not drawn</summary>
        private static void ClearTree(TreeView tree)
        {
            Helper.BeginUpdateFast(tree);

            try { tree.Nodes.Clear(); }
            finally { Helper.EndUpdateFast(tree); }
        }

        /// <summary>
        /// Empties the windows before another world is opened. With a big world it takes seconds:
        /// a caller that goes on with long work opens a ProgressScope first.
        /// </summary>
        public void ResetInterface()
        {
            ObjTree.globalEntries.Clear();
            ClearTree(OrbisNeu.objTreeWin.globalTree);
            //OrbisNeu.objTreeWin.matTree.Nodes.Clear();
            OrbisNeu.objTreeWin.quickTree.Nodes.Clear();
            OrbisNeu.objectsWin.BlockInterfaceWhileCameraMoving(false);
            OrbisNeu.objectsWin.Reset();

            OrbisNeu.vobList.ClearListBox();
            ObjectsWindow.CleanProps();
            toolStripMenuItemMerge.Enabled = false;
            saveZenToolStripMenuItem.Enabled = false;
            saveUncZenToolStrip.Enabled = false;
            toolStripMenuExtractMesh.Enabled = false;
            compileLightToolStrip.Enabled = false;
            compileWorldToolStrip.Enabled = false;
            analyseWaynetToolStripMenuItem.Enabled = false;
            playHeroToolStrip.Enabled = false;
            playFromCameraToolStrip.Enabled = false;
            rainToolStripMenuItem.Enabled = false;
            cameraCoordsToolStrip.Enabled = false;
            dayTimeToolStrip.Enabled = false;
            toolStripMenuResetWorld.Enabled = false;
            toolStripMenuItemMergeMesh.Enabled = false;
            stripSpecialFunctions.Enabled = false;
            OrbisNeu.pfxWin.ToggleInterface(false);
            OrbisNeu.errorForm.ToggleInterface(false);
            OrbisNeu.vobCatForm.ToggleInterface(false);
            OrbisNeu.uvForm.ToggleInterface(false);
            // UnionNET.partWin.listBoxParticles.Items.Clear();
            // UnionNET.partWin.listBoxItems.Items.Clear();
        }



        private void MainForm_Load(object sender, EventArgs e)
        {

            renderTarget = new Form();
            renderTarget.TopLevel = false;
            panelMain.Controls.Add(renderTarget);
            renderTarget.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            renderTarget.Dock = DockStyle.Fill;
            renderTarget.Show();

            //toolStripTop.BringToFront();
        }

        public void MainMenuInterfaceToggle(bool mode)
        {
            menuStripTopMain.Enabled = mode;
            toolStripTop.Enabled = mode;
        }


        [DllExport]
        public static void ToggleMainMenuInterface(int mode)
        {
            OrbisNeu.form.MainMenuInterfaceToggle(Convert.ToBoolean(mode));
        }

       

        private void toolStripMenuItem5_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;

            item.Checked = !item.Checked;

            toolStripButtonVobs.Checked = item.Checked;

            Imports.Stack_PushString("showVobs");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            
        }

        private void toolStripMenuItem6_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;

            item.Checked = !item.Checked;

            toolStripButtonWaynet.Checked = item.Checked;

            Imports.Stack_PushString("showWaynet");
            Imports.Extern_SetSetting( Convert.ToInt32(item.Checked));
            
        }

        private void toolStripMenuItem7_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;

            item.Checked = !item.Checked;

            toolStripButtonHelpVobs.Checked = item.Checked;

            Imports.Stack_PushString("showHelpVobs");
            Imports.Extern_SetSetting( Convert.ToInt32(item.Checked));
            
        }


        private void compileLightToolStripMenuItem_Click(object sender, EventArgs e)
        {
            
           OrbisNeu.comLightWin.LoadSettings();
           OrbisNeu.comLightWin.Show();
          
        }
        public void AddText(string text)
        {
            
            OrbisNeu.infoWin.AddText(text);
            Application.DoEvents();
        }

        public void AddText(string text, Color color)
        {

            OrbisNeu.infoWin.AddText(text, color);
            Application.DoEvents();
        }


        private void toolStripButton2_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;

            Imports.Stack_PushString("showWaynet");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            toolStripMenuItem6.Checked = item.Checked;
            
        }

        private void toolStripButton3_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;

            Imports.Stack_PushString("showHelpVobs");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            toolStripMenuItem7.Checked = item.Checked;
            
        }

        private void toolStripButton4_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;
            Imports.Stack_PushString("showVobs");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            toolStripMenuItem5.Checked = item.Checked;
            
        }



        

        private void toolStrip1_MouseEnter(object sender, EventArgs e)
        {
            OrbisNeu.form.Focus();
        }

        public void ToggleWindowOnTop(bool toggle)
        {
            this.TopMost = toggle;
        }


        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            CloseApp();
            e.Cancel = true;
        }

    

        private void compileWorldToolStripMenuItem_Click(object sender, EventArgs e)
        {
            
             OrbisNeu.compWorldWin.LoadSettings();
             OrbisNeu.compWorldWin.Show();
           
        }


        private void jumpTo000ToolStripMenuItem_Click(object sender, EventArgs e)
        {

            Imports.Stack_PushFloat(0);
            Imports.Stack_PushFloat(0);

            Imports.Stack_PushFloat(0);
            Imports.Stack_PushFloat(0);
            Imports.Stack_PushFloat(0);

            Imports.Extern_SetCameraPos();
        }



        private void toolStripButtonInfo_Click(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            if (OrbisNeu.infoWin.Visible)
            {
                OrbisNeu.infoWin.Hide();
                btn.Checked = false;
            }
            else
            {
                OrbisNeu.infoWin.Show();
                btn.Checked = true;
            }
        }

        private void toolStripButtonBig_Click(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;
            if (OrbisNeu.objectsWin.Visible)
            {
                btn.Checked = false;
                OrbisNeu.objectsWin.Hide();
            }
            else
            {
                btn.Checked = true;
                OrbisNeu.objectsWin.Show();
            }
        }

        private void toolStripButtonSound_Click(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            


            if (OrbisNeu.soundWin.Visible)
            {
                btn.Checked = false;
                Properties.Settings.Default.SoundWinLocation = OrbisNeu.soundWin.Location;
                OrbisNeu.soundWin.Hide();
            }
            else
            {
                btn.Checked = true;
                OrbisNeu.soundWin.Show();
            }



            if (Properties.Settings.Default.SoundWinLocation != null)
            {
                OrbisNeu.soundWin.Location = Properties.Settings.Default.SoundWinLocation;
            }
        }

        private void toolStripButtonTree_Click(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            if (OrbisNeu.objTreeWin.Visible)
            {
                btn.Checked = false;
                OrbisNeu.objTreeWin.Hide();
            }
            else
            {
                btn.Checked = true;
                OrbisNeu.objTreeWin.Show();
            }
        }

        private void toolStripButton8_Click_1(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            if (OrbisNeu.propWin.Visible)
            {
                btn.Checked = false;
                OrbisNeu.propWin.Hide();
            }
            else
            {
                btn.Checked = true;
                OrbisNeu.propWin.Show();
            }
        }

        private void toolStripButton9_Click_1(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            if (OrbisNeu.vobList.Visible)
            {
                btn.Checked = false;
                OrbisNeu.vobList.Hide();
            }
            else
            {
                btn.Checked = true;
                OrbisNeu.vobList.Show();
            }
        }


        [DllExport]
        public static void Menu_Toggle(int type)
        {
            ToggleMenuType toggleType = (ToggleMenuType)type;

            switch (toggleType)
            {
                case ToggleMenuType.ToggleVobs: OrbisNeu.form.toolStripButtonVobs_Click(OrbisNeu.form.toolStripButtonVobs, null);  break;
                case ToggleMenuType.ToggleWaynet: OrbisNeu.form.toolStripButtonWaynet_Click(OrbisNeu.form.toolStripButtonWaynet, null); break;
                case ToggleMenuType.ToggleHelpers: OrbisNeu.form.toolStripButtonHelpVobs_Click(OrbisNeu.form.toolStripButtonHelpVobs, null); break;
                case ToggleMenuType.ToggleBbox: OrbisNeu.form.toolStripButtonBBox_Click_1(OrbisNeu.form.toolStripButtonBBox, null); break;
                case ToggleMenuType.ToggleInvis: OrbisNeu.form.toolStripButtonInvisible_Click(OrbisNeu.form.toolStripButtonInvisible, null); break;
            }

        }


        private void toolStripButtonVobs_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;

            Imports.Stack_PushString("showVobs");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            toolStripMenuItem5.Checked = item.Checked;
            
        }

        private void toolStripButtonWaynet_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;

            Imports.Stack_PushString("showWaynet");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            toolStripMenuItem6.Checked = item.Checked;
            
        }

        private void toolStripButtonHelpVobs_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;
            Imports.Stack_PushString("showHelpVobs");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            toolStripMenuItem7.Checked = item.Checked;
            
        }

        private void toolStripButtonBBox_Click_1(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;
            Imports.Stack_PushString("drawBBoxGlobal");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            
        }

        private void toolStripButtonInvisible_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            item.Checked = !item.Checked;

            Imports.Stack_PushString("showInvisibleVobs");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
            
        }

        private void ToolStripMenuTimeMorning_Click(object sender, EventArgs e)
        {
            Imports.Extern_SetTime(7, 0);
        }

        private void ToolStripMenuTimeDay_Click(object sender, EventArgs e)
        {
            Imports.Extern_SetTime(12, 0);
        }

        private void ToolStripMenuTimeEvening_Click(object sender, EventArgs e)
        {
            Imports.Extern_SetTime(17, 0);
        }

        private void ToolStripMenuTimeNight_Click(object sender, EventArgs e)
        {
            Imports.Extern_SetTime(0, 0);
        }

        private void analyseWaynetMenuItem_Click(object sender, EventArgs e)
        {
            Imports.Extern_AnalyseWaynet();

            string resultStr = Imports.Stack_PeekString();

            if (resultStr.Length == 0)
            {
                MessageBox.Show(Localizator.Get("waynetMsg"));
            }
            else
            {
                MessageBox.Show(resultStr);
            }
        }

        private void playHeroToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Imports.Extern_PlayHero();
        }

        private void playFromCameraToolStrip_Click(object sender, EventArgs e)
        {
            Imports.Extern_PlayFromCamera();
        }

        public static Image CaptureScreens(params Screen[] screens)
        {
            if (screens == null || screens.Length == 0)
                throw new ArgumentNullException("screens");

            // Order them in logical left-to-right fashion.
            var orderedScreens = screens.OrderBy(s => s.Bounds.Left).ToList();
            // Calculate the total width needed to fit all the screen into a single image
            var totalWidth = orderedScreens.Sum(s => s.Bounds.Width);
            // In order to handle screens of different sizes, make sure to make the Bitmap large enough to fit the tallest screen
            var maxHeight = orderedScreens.Max(s => s.Bounds.Top + s.Bounds.Height);

            var bmp = new Bitmap(totalWidth, maxHeight);
            int offset = 0;

            // Copy each screen to the bitmap
            using (var g = Graphics.FromImage(bmp))
            {
                foreach (var screen in orderedScreens)
                {
                    g.CopyFromScreen(screen.Bounds.Left, screen.Bounds.Top, offset, screen.Bounds.Top, screen.Bounds.Size);
                    offset += screen.Bounds.Width;
                }
            }

            return bmp;
        }


        private void toolStripTop_MouseClick(object sender, MouseEventArgs e)
        {
            Imports.Extern_ClearMouseClick();
        }

        private void menuStripTopMain_MouseClick(object sender, MouseEventArgs e)
        {
            Imports.Extern_ClearMouseClick();
        }

        private void menuStripTopMain_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            Imports.Extern_ClearMouseClick();
        }

        private void toolStripTop_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            Imports.Extern_ClearMouseClick();
        }

        private void aboutMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show("OrbisNeu (version " + Constants.SPACER_VERSION + ") by PanGur, 2026", Localizator.Get("MENU_TOP_ABOUT"));
        }

        private void enterCoordsToolStipMenuItem_Click(object sender, EventArgs e)
        {
            OrbisNeu.camCoordsWin.Show();
        }

        // Settings -> Main: the whole settings page.
        private void mainToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OrbisNeu.settingsMain.ShowSettings(null);
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {

            //dont manage keys while is in game mode (controlling the player)
            if (Imports.Extern_IsGameModActive() != 0)
            {
                //ConsoleEx.WriteLineRed(e.KeyCode.ToString());
                e.Handled = true;
                e.SuppressKeyPress = e.Alt;
            }
   
            /*
            if (e.KeyCode == Keys.S && e.Control)
            {
                saveZENToolStripMenuItem_Click(null, null);
                e.Handled = true;
            }
            */
        }

        

        private void keyBindingsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OrbisNeu.keysWin.Show();
        }

        private void toolStripButtonInfo_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void toolStripSeparator6_Click(object sender, EventArgs e)
        {

        }

        private void pfxEditorToolStrip_Click(object sender, EventArgs e)
        {
            OrbisNeu.pfxWin.Show();
            OrbisNeu.pfxWin.LoadAllPfx();
        }

    

        private void freezeTimeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;

            item.Checked = !item.Checked;

            Imports.Stack_PushString("holdTime");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));

            Imports.Extern_FreezeTime(Convert.ToInt32(item.Checked));
        }

        public void UncheckRenderMode()
        {
            for (int i = 0; i < renderModeToolStripMenuItem.DropDownItems.Count; i++)
            {
                var element = renderModeToolStripMenuItem.DropDownItems[i] as ToolStripMenuItem;

                if (element != null)
                {
                    element.Checked = false;
                }

            }
        }
        private void normalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;


            UncheckRenderMode();
            item.Checked = true;
            Imports.Extern_SetRenderMode(0);
        }

        private void mATERIALWIREToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            UncheckRenderMode();
            item.Checked = true;
            Imports.Extern_SetRenderMode(1);
        }

        private void fLATToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            UncheckRenderMode();
            item.Checked = true;
            Imports.Extern_SetRenderMode(2);
        }

        private void wIREToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ToolStripMenuItem item = sender as ToolStripMenuItem;
            UncheckRenderMode();
            item.Checked = true;
            Imports.Extern_SetRenderMode(3);
        }

        private void toolStripButtonMaterial_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            if (OrbisNeu.matFilterWin.Visible)
            {
                Imports.Stack_PushString(Localizator.Get("noSelectToolNowFilterMat"));
                Imports.Extern_PrintRed();
                return;
            }


            item.Checked = !item.Checked;

            Imports.Stack_PushString("bToggleWorkMode");


            if (item.Checked)
            {
                toolStripButtonGrass.Checked = false;
                toolStripButtonMulti.Checked = false;
            }
   

            int mode = item.Checked ? 1 : 0;
            Imports.Extern_SetSetting(mode);

            if (!item.Checked)
            { 
                Imports.Extern_OnExitPolySelectMod();
            }
            
        }

        private void toolStripButtonGrass_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            if (OrbisNeu.matFilterWin.Visible)
            {
                Imports.Stack_PushString(Localizator.Get("noSelectToolNowFilterMat"));
                Imports.Extern_PrintRed();
                return;
            }

            item.Checked = !item.Checked;

            int mode = item.Checked ? 2 : 0;


            if (item.Checked)
            {
                OrbisNeu.grassWin.Show();

                toolStripButtonMaterial.Checked = false;
                toolStripButtonMulti.Checked = false;
            }
            else
            {
                Properties.Settings.Default.GrassWinLocation = OrbisNeu.grassWin.Location;
                OrbisNeu.grassWin.Hide();
            }

            (toolStripTop.Items[15] as ToolStripButton).Checked = false;

            Imports.Stack_PushString("bToggleWorkMode");
            Imports.Extern_SetSetting(mode);

            if (Properties.Settings.Default.GrassWinLocation != null)
            {
                OrbisNeu.grassWin.Location = Properties.Settings.Default.GrassWinLocation;
            }
        }

        private void toolStripButtonMulti_Click(object sender, EventArgs e)
        {
            ToolStripButton item = sender as ToolStripButton;

            if (OrbisNeu.matFilterWin.Visible)
            {
                Imports.Stack_PushString(Localizator.Get("noSelectToolNowFilterMat"));
                Imports.Extern_PrintRed();
                return;
            }

            item.Checked = !item.Checked;

            int mode = item.Checked ? 3 : 0;
            multiSelectionWindow.UpdateLanguage();

            if (item.Checked)
            {
                toolStripButtonMaterial.Checked = false;
                toolStripButtonGrass.Checked = false;
            }

            Imports.Stack_PushString("bToggleWorkMode");
            Imports.Extern_SetSetting(mode);
            RefreshMultiSelectionWindow();
        }

        private void testCoordsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            
            ConsoleEx.WriteLineRed("objTreeWin.Location: " + OrbisNeu.objTreeWin.Location);
            ConsoleEx.WriteLineRed("objectsWin.Location: " + OrbisNeu.objectsWin.Location);
            ConsoleEx.WriteLineRed("vobList.Location: " + OrbisNeu.vobList.Location);
            ConsoleEx.WriteLineRed("infoWin.Location: " + OrbisNeu.infoWin.Location);
            ConsoleEx.WriteLineRed("propWin.Location: " + OrbisNeu.propWin.Location);
            ConsoleEx.WriteLineRed("grassWin.Location: " + OrbisNeu.grassWin.Location);
        }

        private void stripSpecialFormVobsVisuals_Click(object sender, EventArgs e)
        {

            string fileName = currentWorldName;

            fileName = fileName.Replace(".ZEN", "");
            fileName = fileName.Replace(".3DS", "");

            SaveFileDialog saveFileDialog1 = new SaveFileDialog();

            saveFileDialog1.Filter = Constants.FILE_FILTER_HTML;
            saveFileDialog1.FilterIndex = 1;
            saveFileDialog1.RestoreDirectory = true;
            saveFileDialog1.InitialDirectory = "./";
            saveFileDialog1.FileName = "_REPORT_" + fileName + ".html";

            if (saveFileDialog1.ShowDialog(this) == DialogResult.OK)
            {
                string path = Path.GetFullPath(saveFileDialog1.FileName);

                Imports.Stack_PushString(path);

                Imports.Extern_SaveVobVisualsUnique();

            }
        }

        private void toolStripButtonNoGrass_Click(object sender, EventArgs e)
        {
            Imports.Extern_ToggleNoGrass();
            ToolStripButton btn = sender as ToolStripButton;

            btn.Checked = !btn.Checked;
        }

        private void toolStripButton1_Click(object sender, EventArgs e)
        {
            
            ToolStripButton btn = sender as ToolStripButton;

            if (OrbisNeu.macrosWin.Visible)
            {
                btn.Checked = false;
                Properties.Settings.Default.MacrosWinLocation = OrbisNeu.macrosWin.Location;
                OrbisNeu.macrosWin.Hide();
            }
            else
            {
                btn.Checked = true;
                OrbisNeu.macrosWin.Show();
            }



            if (Properties.Settings.Default.MacrosWinLocation != null)
            {
                OrbisNeu.macrosWin.Location = Properties.Settings.Default.MacrosWinLocation;
            }

        }


        private void menuStrip1_MouseEnter(object sender, EventArgs e)
        {
            OrbisNeu.form.Focus();

           
        }


        private void menuStripTopMain_MouseLeave(object sender, EventArgs e)
        {
            
        }

        private void menuStripTopMain_Enter(object sender, EventArgs e)
        {
            
        }

        private void menuStripTopMain_Leave(object sender, EventArgs e)
        {
            
        }

        private void menuStrip1_MouseMove(object sender, MouseEventArgs e)
        {
           
            
        }

        private void ToolStripMenuWorld_MouseMove(object sender, MouseEventArgs e)
        {
           
        }

        private void ToolStripMenuWorld_MouseLeave(object sender, EventArgs e)
        {
            
        }

        private void ToolStripMenuWorld_MouseEnter(object sender, EventArgs e)
        {
            
        }

        private void ToolStripMenuWorld_Click(object sender, EventArgs e)
        {

        }

        private void MainForm_MouseClick(object sender, MouseEventArgs e)
        {
           
        }



        public static bool IsMouseOverControl(Control c)
        {
            return c.ClientRectangle.Contains(c.PointToClient(Cursor.Position));
        }

        [DllExport]
        public static void TogglePickMaterialIcon(int val)
        {
            OrbisNeu.form.toolStripButtonMaterial.Checked = Convert.ToBoolean(val);
        }

        // blocks clicks inside the windows
        [DllExport]
        public static int IsClickBlocked()
        {
            return IsSceneClickBlocked();
        }

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point point);

        [DllImport("user32.dll")]
        private static extern bool IsChild(IntPtr parent, IntPtr window);

        [DllImport("user32.dll")]
        private static extern int GetWindowThreadProcessId(IntPtr window, out int process);

        // A click belongs to the scene if no menu is open and the scene itself lies under the mouse. Windows is asked
        // about it every time: remembered states (a selected menu item, a window that is "visible" behind the main one)
        // could stay after Alt or Esc, and then the scene did not react to the mouse.
        private static int IsSceneClickBlocked()
        {
            var form = OrbisNeu.form;

            if (form == null || form.IsDisposed || form.renderTarget == null) return 1;

            return form.IsMenuOpen() || !form.IsSceneUnderMouse() ? 1 : 0;
        }

        private bool IsMenuOpen()
        {
            if (pickMenu != null && pickMenu.Visible) return true;

            return menuStripTopMain.Items.OfType<ToolStripMenuItem>()
                .Any(item => item.HasDropDownItems && item.DropDown.Visible);
        }

        private bool IsSceneUnderMouse()
        {
            IntPtr window = WindowFromPoint(Cursor.Position);

            if (window == renderTarget.Handle || window == panelMain.Handle || IsChild(renderTarget.Handle, window)) return true;

            // overlays of other programs do not take the clicks of the editor
            int process;
            GetWindowThreadProcessId(window, out process);

            return window != IntPtr.Zero && process != Process.GetCurrentProcess().Id && IsMouseOverControl(renderTarget);
        }

        private void toolStripButtonFilter_Click(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            if (OrbisNeu.matFilterWin.Visible)
            {
                btn.Checked = false;
                Properties.Settings.Default.MatFilterWinLocation = OrbisNeu.matFilterWin.Location;
                OrbisNeu.matFilterWin.Hide();
                Imports.Extern_SetFilterMatActive(false);
            }
            else
            {
                btn.Checked = true;
                Imports.Extern_SetFilterMatActive(true);
                OrbisNeu.matFilterWin.Show();
                
            }



            if (Properties.Settings.Default.MatFilterWinLocation != null)
            {
                OrbisNeu.matFilterWin.Location = Properties.Settings.Default.MatFilterWinLocation;
            }
        }

        private void menuStripTopMain_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }


        public void SetIconActive(string winName, bool active)
        {
            if (winName == "matfilter")
            {
                toolStripButtonFilter.Checked = active;
            }
            else if (winName == "macros")
            {
                toolStripButtonMacros.Checked = active;
            }
            else if (winName == "grass")
            {
                toolStripButtonGrass.Checked = active;
            }
            else if (winName == "sound")
            {
                toolStripButtonSound.Checked = active;
            }
            else if (winName == "info")
            {
                toolStripButtonInfo.Checked = active;
            }
            else if (winName == "object")
            {
                toolStripButtonBig.Checked = active;
            }
            else if (winName == "vobCont")
            {
                toolStripButtonVobCont.Checked = active;
            }
            else if (winName == "props")
            {
                toolStripButtonProps.Checked = active;
            }
            else if (winName == "objlist")
            {
                toolStripButtonTree.Checked = active;
            }

            
        }

        private void dayTimeToolStrip_TextChanged(object sender, EventArgs e)
        {
            
        }

        private void toolStripTextTimeSet_TextChanged(object sender, EventArgs e)
        {

            
        }

        private void toolStripTextTimeSet_KeyDown(object sender, KeyEventArgs e)
        {

           
        }

        private void toolStripTextTimeSet_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)13)
            {
                var box = sender as ToolStripTextBox;


                string text = box.Text.Trim();

                if (text.Contains(' '))
                {
                    var split = text.Split(' ');

                    if (split.Length == 2)
                    {
                        int h = 0;
                        int m = 0;

                        if (int.TryParse(split[0], out h))
                        {
                            if (int.TryParse(split[1], out m))
                            {
                                Imports.Extern_SetTime(h, m);
                            }
                        }
                    }

                }
            }
            
        }

        private void menuStripTopMain_KeyDown(object sender, KeyEventArgs e)
        {

        }

        [DllExport]
        public static void UpdateSpacerTitle()
        {
            string name = Imports.Stack_PeekString();

            OrbisNeu.form.UpdateSpacerCaption(name);
        }

        private void toolStripVobVisualInfo_Click(object sender, EventArgs e)
        {
            ToolStripButton btn = sender as ToolStripButton;

            btn.Checked = !btn.Checked;

            Imports.Extern_ToggleVisualVobInfo(btn.Checked);
        }

        private void toolStripButtonPfxEditor_Click(object sender, EventArgs e)
        {


            if (OrbisNeu.pfxWin.Visible)
            {
                OrbisNeu.pfxWin.Hide();
            }
            else
            {
                OrbisNeu.pfxWin.Show();
                OrbisNeu.pfxWin.LoadAllPfx();
            }
        }

        private void toolStripButtonErrorReport_Click(object sender, EventArgs e)
        {
            if (OrbisNeu.errorForm.Visible)
            {
                OrbisNeu.errorForm.Hide();
            }
            else
            {
                OrbisNeu.errorForm.Show();
            }
        }

        private void toolStripButtonCatalog_Click(object sender, EventArgs e)
        {
            if (OrbisNeu.vobCatForm.Visible)
            {
                OrbisNeu.vobCatForm.Hide();
            }
            else
            {
                OrbisNeu.vobCatForm.Show();
            }
        }

        private void toolStripButtonUV_Click(object sender, EventArgs e)
        {
            if (OrbisNeu.uvForm.Visible)
            {
                OrbisNeu.uvForm.Hide();
            }
            else
            {
                OrbisNeu.uvForm.Show();
            }
        }

        [DllExport]
        public static void CallUIAction(int value)
        {
            OrbisNeuInterfaceAction actionType = (OrbisNeuInterfaceAction)value;

            switch (actionType)
            {
                case OrbisNeuInterfaceAction.SPACER_UI_ACTION_OPEN_ZEN:
                    {
                        OrbisNeu.form.openZENToolStripMenuItem_Click(null, EventArgs.Empty);
                        break;
                    }
                case OrbisNeuInterfaceAction.SPACER_UI_ACTION_OPEN_MESH:
                    {
                        OrbisNeu.form.toolStripMenuItem1_Click(null, EventArgs.Empty);
                        break;
                    }
            }
        }

        private void stopRainToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Imports.Extern_ChangeRain((int)SpacerRainType.SPACER_RAIN_TYPE_STOP);
        }

        private void startRainsmoothlyToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Imports.Stack_PushString("holdTime");
            Imports.Extern_SetSetting(0);
            Imports.Extern_FreezeTime(0);

            Imports.Extern_ChangeRain((int)SpacerRainType.SPACER_RAIN_TYPE_SMOOTH);
        }

        private void startRainfullyToolStripMenuItem_Click(object sender, EventArgs e)
        {

            Imports.Stack_PushString("holdTime");
            Imports.Extern_SetSetting(0);
            Imports.Extern_FreezeTime(0);

            Imports.Extern_ChangeRain((int)SpacerRainType.SPACER_RAIN_TYPE_FULL);
        }

        private void toolStripButtonMaterial_CheckedChanged(object sender, EventArgs e)
        {
            OrbisNeu.objTreeWin.labelPolySelectionActive.Text = Localizator.Get("LABEL_POLYS_SELECT_ACTIVE");
            OrbisNeu.objTreeWin.labelPolySelectionActive.Visible = toolStripButtonMaterial.Checked;
            OrbisNeu.objTreeWin.tabControlObjectList.Enabled = !toolStripButtonMaterial.Checked;
        }

        private void toolStripTop_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void toolStripButtonAxis_Click(object sender, EventArgs e)
        {

            if (Imports.Extern_IsWorldLoaded() == 0 || currentWorldName.Length == 0)
            {
                return;
            }

            ToolStripButton item = sender as ToolStripButton;


            item.Checked = !item.Checked;

            Imports.Stack_PushString("showAxisSystem");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
        }

        /// <summary>The gizmo was switched with its key: show the state on the button.</summary>
        [DllExport]
        public static void SetGizmoButton(int active)
        {
            OrbisNeu.form.toolStripButtonGizmo.Checked = Convert.ToBoolean(active);
        }

        private void toolStripButtonGizmo_Click(object sender, EventArgs e)
        {

            if (Imports.Extern_IsWorldLoaded() == 0 || currentWorldName.Length == 0)
            {
                return;
            }

            ToolStripButton item = sender as ToolStripButton;


            item.Checked = !item.Checked;

            Imports.Stack_PushString("showGizmo");
            Imports.Extern_SetSetting(Convert.ToInt32(item.Checked));
        }
    }
}
