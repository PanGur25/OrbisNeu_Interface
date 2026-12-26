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
    // Opening, saving and merging of worlds and meshes
    public partial class MainForm
    {
         [DllExport]
        public static void LoadZenAuto()
        {
            string path = Imports.Stack_PeekString();

            if (!File.Exists(path))
            {
                return;
            }

            ShowLoadedWorld(path, delegate
            {
                Imports.Stack_PushString(path);
                Imports.Extern_LoadWorld();
            });
        }

        // The same world again, with the mods which are on now
        public static void ReloadWorld()
        {
            Imports.Extern_GetOpenedWorld();
            string path = Imports.Stack_PeekString();

            if (Imports.Extern_IsWorldLoaded() == 0 || path.Length == 0)
            {
                MessageBox.Show(Localizator.Get("MODS_NO_WORLD"), Localizator.Get("groupBoxInfo"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!File.Exists(path))
            {
                MessageBox.Show(path + ": " + Localizator.Get("MODS_NO_FILE"), Localizator.Get("groupBoxInfo"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Imports.Extern_HasUnsavedChanges() != 0
                && MessageBox.Show(Localizator.Get("MODS_UNSAVED"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Warning) != DialogResult.OK)
            {
                return;
            }

            ShowLoadedWorld(path, delegate { Imports.Extern_ReloadWorld(); });
        }

        private static void ShowLoadedWorld(string path, Action load)
        {
            string fileName = Path.GetFileName(path);

            Stopwatch s = new Stopwatch();
            s.Start();


            Imports.Stack_PushString("fullPathTitle");

            if (Imports.Extern_GetSetting() != 0)
            {
                OrbisNeu.form.UpdateSpacerCaption(path);
            }
            else
            {
                OrbisNeu.form.UpdateSpacerCaption(fileName);
            }

           
            using (new ProgressScope("PROGRESS_LOAD_WORLD"))
            {
                OrbisNeu.form.ResetInterface();

                OrbisNeu.form.AddText(fileName + " " + Localizator.Get("isLoading"), Color.FromArgb(255, 255, 0, 0));
                ConsoleEx.WriteLineGreen(fileName + " " + Localizator.Get("isLoading"));

                OrbisNeu.form.currentWorldName = fileName;

                load();
            }

            s.Stop();


            Utils.PrintTimeInfo("loadZenTime", s.Elapsed.Ticks);

            OrbisNeu.form.toolStripMenuItemMerge.Enabled = false;
            OrbisNeu.form.saveZenToolStripMenuItem.Enabled = true;
            OrbisNeu.form.saveUncZenToolStrip.Enabled = true;
            OrbisNeu.form.toolStripMenuExtractMesh.Enabled = true;
            

            OrbisNeu.form.analyseWaynetToolStripMenuItem.Enabled = true;
            OrbisNeu.form.playHeroToolStrip.Enabled = true;
            OrbisNeu.form.playFromCameraToolStrip.Enabled = true;
            OrbisNeu.form.rainToolStripMenuItem.Enabled = true;
            OrbisNeu.form.stripSpecialFunctions.Enabled = true;
            OrbisNeu.form.cameraCoordsToolStrip.Enabled = true;
            OrbisNeu.form.dayTimeToolStrip.Enabled = true;
            OrbisNeu.form.toolStripMenuResetWorld.Enabled = true;
            OrbisNeu.form.compileWorldToolStrip.Enabled = OrbisNeu.form.IsWorldCanBeCompiled();
            OrbisNeu.form.compileLightToolStrip.Enabled = true;
        }




        private void openZENToolStripMenuItem_Click(object sender, EventArgs e)
        {
            openFileDialog.Filter = Constants.FILE_FILTER_OPEN_ZEN;

            Imports.Stack_PushString("zenzPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());

            //ConsoleEx.WriteLineRed(path);


            openFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);


            openFileDialog.RestoreDirectory = true;
            openFileDialog.FileName = String.Empty;

            if (openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;

                if (filePath.ToUpper().Contains(".3DS"))
                {
                    MessageBox.Show(Localizator.Get("ZEN_BAD_NAME"));
                    return;
                }


                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(openFileDialog.FileName))));
                Imports.Stack_PushString("zenzPath");
                Imports.Extern_SetSettingStr();


                Imports.Stack_PushString(Utils.FixPath(openFileDialog.FileName));
                Imports.Stack_PushString("openLastZenPath");
                Imports.Extern_SetSettingStr();

               


                Imports.Stack_PushString("fullPathTitle");

                if (Imports.Extern_GetSetting() != 0)
                {
                    UpdateSpacerCaption(filePath);
                }
                else
                {
                    UpdateSpacerCaption(openFileDialog.SafeFileName);
                }
               

                Stopwatch s = new Stopwatch();
                s.Start();

                using (new ProgressScope("PROGRESS_LOAD_WORLD"))
                {
                    ResetInterface();

                    OrbisNeu.form.AddText(openFileDialog.SafeFileName + " " + Localizator.Get("isLoading"), Color.FromArgb(255, 255, 0, 0));
                    ConsoleEx.WriteLineGreen(openFileDialog.SafeFileName + " " + Localizator.Get("isLoading"));

                    currentWorldName = openFileDialog.SafeFileName;

                    Imports.Stack_PushInt(openFileDialog.FilterIndex);
                    Imports.Stack_PushString(filePath);

                    MainMenuInterfaceToggle(false);
                    Imports.Extern_LoadWorld();
                    MainMenuInterfaceToggle(true);
                }
                s.Stop();


                Utils.PrintTimeInfo("loadZenTime", s.Elapsed.Ticks);


                toolStripMenuItemMerge.Enabled = false;

                /*
                if (!Imports.Extern_IsWorldCompiled())
                {
                    OrbisNeu.form.toolStripMenuItemMerge.Enabled = true;
                    OrbisNeu.form.compileWorldToolStrip.Enabled = true;
                    OrbisNeu.form.dayTimeToolStrip.Enabled = true;
                    OrbisNeu.form.toolStripMenuResetWorld.Enabled = true;
                }
                else
                {
                    OrbisNeu.form.compileLightToolStrip.Enabled = true;
                    OrbisNeu.form.saveZenToolStripMenuItem.Enabled = true;
                    OrbisNeu.form.analyseWaynetToolStripMenuItem.Enabled = true;
                    OrbisNeu.form.playHeroToolStrip.Enabled = true;
                    OrbisNeu.form.playFromCameraToolStrip.Enabled = true;
                    OrbisNeu.form.cameraCoordsToolStrip.Enabled = true;
                    OrbisNeu.form.dayTimeToolStrip.Enabled = true;
                    OrbisNeu.form.toolStripMenuResetWorld.Enabled = true;
                }
                */

                OrbisNeu.form.compileLightToolStrip.Enabled = true;
                OrbisNeu.form.saveZenToolStripMenuItem.Enabled = true;
                OrbisNeu.form.saveUncZenToolStrip.Enabled = true;
                OrbisNeu.form.toolStripMenuExtractMesh.Enabled = true;
                OrbisNeu.form.analyseWaynetToolStripMenuItem.Enabled = true;
                OrbisNeu.form.playHeroToolStrip.Enabled = true;
                OrbisNeu.form.playFromCameraToolStrip.Enabled = true;
                OrbisNeu.form.rainToolStripMenuItem.Enabled = true;
                OrbisNeu.form.stripSpecialFunctions.Enabled = true;
                OrbisNeu.form.cameraCoordsToolStrip.Enabled = true;
                OrbisNeu.form.dayTimeToolStrip.Enabled = true;
                OrbisNeu.form.toolStripMenuResetWorld.Enabled = true;
                OrbisNeu.form.compileWorldToolStrip.Enabled = OrbisNeu.form.IsWorldCanBeCompiled();
                OrbisNeu.form.compileLightToolStrip.Enabled = true;

                OrbisNeu.pfxWin.ToggleSelectPFX(true);
                OrbisNeu.errorForm.ToggleInterface(true);
                OrbisNeu.vobCatForm.ToggleInterface(true);
                OrbisNeu.uvForm.ToggleInterface(true);
            }



        }




        

        private void saveZENToolStripMenuItem_Click(object sender, EventArgs e)
        {
         

            saveFileDialog.Filter = Constants.FILE_FILTER_SAVE_ZEN;

            //saveFileDialog1.InitialDirectory = Directory.GetCurrentDirectory() + "../_WORK/DATA/Worlds/";


            if (Imports.Extern_CheckBadVisuals() == 1)
            {
                DialogResult result = MessageBox.Show(
                          Localizator.Get("CHECK_EMPTY_VISUALS_SAFE"),
                          Localizator.Get("groupBoxInfo"),

                          MessageBoxButtons.YesNo,
                          MessageBoxIcon.Information,
                          MessageBoxDefaultButton.Button1,
                          MessageBoxOptions.DefaultDesktopOnly
                    );

                if (result == DialogResult.No)
                {
                    return;
                }

                Application.DoEvents();
            }

            Imports.Stack_PushString("zenzPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());

            saveFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);
            saveFileDialog.RestoreDirectory = true;
            saveFileDialog.FilterIndex = 0;
            //Console.WriteLine(openFileDialog1.InitialDirectory);

            if (currentWorldName.Contains("_VOBS_"))
            {
                currentWorldName = currentWorldName.Replace("_VOBS_", "");
            }



            string zenName = Utils.GetZenName(currentWorldName);

            if (zenName.Contains(".3DS"))
            {
                zenName = zenName.Replace(".3DS", "");
            }


            //Path.GetFileName(currentWorldName.Replace(".zen", "").Replace(".ZEN", ""));


            if (!Utils.IsValidFileName(zenName, out string err))
            {
                Imports.Stack_PushString(Localizator.Get("WIN_MESSAGE_ERROR_2"));
                Imports.Extern_PrintRed();

                MessageBox.Show(this, err, Localizator.Get("WIN_MESSAGE_ERROR_2"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }


            //zenName = Utils.CorrectZenName(zenName);
            saveFileDialog.FileName = zenName;


            if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                // uncompiled zen
                if (saveFileDialog.FilterIndex == 1)
                {

                }
                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(saveFileDialog.FileName))));
                Imports.Stack_PushString("zenzPath");
                Imports.Extern_SetSettingStr();


                Imports.Stack_PushString(Utils.FixPath((saveFileDialog.FileName)));
                Imports.Stack_PushString("openLastZenPath");
                Imports.Extern_SetSettingStr();

                string filePath = saveFileDialog.FileName;
                string selectedFileName = Path.GetFileName(saveFileDialog.FileName);


                Imports.Stack_PushString("fullPathTitle");

                if (Imports.Extern_GetSetting() != 0)
                {
                    OrbisNeu.form.UpdateSpacerCaption(filePath);
                }
                else
                {
                    UpdateSpacerCaption(selectedFileName);
                }

               


                if (saveFileDialog.FilterIndex == 2)
                {
                    //filePath = filePath.Replace(".zen", "") + "_vobs.zen";
                }

                bool sortPolys = true;

                int polysCountLoc = Imports.Extern_GetPolysCount();

                //ConsoleEx.WriteLineRed("Polys: " + polysCountLoc + " Check: " + OrbisNeu.settingsMain.GetFlag("checkBoxShowPolysSort"));


                ToggleWindowOnTop(true);

                if (OrbisNeu.settingsMain.GetFlag("checkBoxShowPolysSort") && polysCountLoc >= 200000)
                {
                    DialogResult result = MessageBox.Show(
                          Localizator.Get("CHECK_SORTING_POLYS"),
                          Localizator.Get("groupBoxInfo"),

                          MessageBoxButtons.YesNo,
                          MessageBoxIcon.Information,
                          MessageBoxDefaultButton.Button1,
                          MessageBoxOptions.DefaultDesktopOnly
                    );

                    if (result == DialogResult.No)
                    {
                        sortPolys = false;
                    }
                    Application.DoEvents();

                }

                ToggleWindowOnTop(false);


                Stopwatch s = new Stopwatch();
                s.Start();


               // ConsoleEx.WriteLineGreen(selectedFileName + " " + Localizator.Get("IS_SAVING"));
                OrbisNeu.form.AddText(selectedFileName + " " + Localizator.Get("IS_SAVING"));

                MainMenuInterfaceToggle(false);

                Imports.Stack_PushString(filePath);
                Imports.Stack_PushInt(Convert.ToInt32(sortPolys));
                Imports.Extern_SaveWorld( saveFileDialog.FilterIndex - 1);

                MainMenuInterfaceToggle(true);

                s.Stop();

                Utils.PrintTimeInfo("saveZenTime", s.Elapsed.Ticks);


            }
            
        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            bool firstMesh = true;
            int countLoaded = 0;
            Stopwatch sAll = new Stopwatch();

            openFileDialog.Filter = Constants.FILE_FILTER_OPEN_MESH;
            

            Imports.Stack_PushString("meshPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());
            //MessageBox.Show(path);

            openFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);

            openFileDialog.RestoreDirectory = true;
            openFileDialog.FileName = String.Empty;
            openFileDialog.Multiselect = true;


            if (openFileDialog.ShowDialog(this) == DialogResult.OK)
            {






                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(openFileDialog.FileName))));
                Imports.Stack_PushString("meshPath");
                Imports.Extern_SetSettingStr();

                using (new ProgressScope("PROGRESS_LOAD_MESH"))
                {
                    ResetInterface();
                    UpdateSpacerCaption(openFileDialog.SafeFileName);

                    MainMenuInterfaceToggle(false);
                    sAll.Start();

               

                    Stopwatch s = new Stopwatch();

                    foreach (string filePath in openFileDialog.FileNames)
                    { 
                        s.Reset();
                        s.Start();

                        string fileNameCurrent = Path.GetFileName(filePath).ToUpper();

                        if (!fileNameCurrent.EndsWith(".3DS"))
                        {
                            continue;
                        }

                        OrbisNeu.form.AddText(fileNameCurrent + " " + Localizator.Get("isLoading"), Color.FromArgb(255, 255, 0, 0));

                        currentWorldName = fileNameCurrent;

                        if (firstMesh)
                        {
                            firstMesh = false;

                            Imports.Stack_PushString(filePath);
                            Imports.Extern_LoadMesh();
                        }
                        else
                        {
                            Imports.Stack_PushString(filePath);
                            Imports.Extern_MergeMesh();
                        }

                        countLoaded++;



                        s.Stop();

                        Utils.PrintTimeInfo("loadMeshTime", s.Elapsed.Ticks);

                    }


                    MainMenuInterfaceToggle(true);
                }
                sAll.Stop();

                if (countLoaded > 1)
                {
                    OrbisNeu.form.AddText("==============");
                    Utils.PrintTimeInfo("loadMeshTimeAll", sAll.Elapsed.Ticks);
                }
                

                Imports.Stack_PushString("CS_IAI_ME_ME");
                Imports.Extern_PlaySound();


                OrbisNeu.form.toolStripMenuItemMerge.Enabled = true;
                OrbisNeu.form.compileWorldToolStrip.Enabled = OrbisNeu.form.IsWorldCanBeCompiled(); ;
                OrbisNeu.form.dayTimeToolStrip.Enabled = true;
                OrbisNeu.form.toolStripMenuResetWorld.Enabled = true;
                OrbisNeu.form.toolStripMenuItemMergeMesh.Enabled = true;
                meshOpenFirst = true;
                currentWorldName = openFileDialog.SafeFileName;
            }

            openFileDialog.Multiselect = false;


        }

        private void toolStripMenuItem8_Click(object sender, EventArgs e)
        {

            if (Imports.Extern_IsWorldCompiled() == 1)
            {
                MessageBox.Show(Localizator.Get("WIN_COMPWORLD_ALREADY_COMP"));
                return;
            }

            openFileDialog.Filter = Constants.FILE_FILTER_MERGE_VOBS;
            openFileDialog.Multiselect = false;


            Imports.Stack_PushString("vobsPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());

            //MessageBox.Show(path);

            openFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);
            openFileDialog.RestoreDirectory = true;

            if (openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;

                string vobsPathSave = Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(openFileDialog.FileName)));

                Imports.Stack_PushString(vobsPathSave);
                Imports.Stack_PushString("vobsPath");
                Imports.Extern_SetSettingStr();

                string zenName = openFileDialog.SafeFileName;

                if (zenName.Contains("_VOBS_"))
                {
                    zenName = zenName.Replace("_VOBS_", "");
                }

                UpdateSpacerCaption(openFileDialog.SafeFileName);


                Stopwatch sAll = new Stopwatch();
                sAll.Start();
                MainMenuInterfaceToggle(false);
                using (new ProgressScope("PROGRESS_MERGE_WORLD"))
                {
                    ResetInterface();


                    OrbisNeu.form.AddText(openFileDialog.SafeFileName + " " + Localizator.Get("isLoading"), Color.FromArgb(255, 255, 0, 0));

                    currentWorldName = openFileDialog.SafeFileName;

                    Imports.Stack_PushString(filePath);
                    Imports.Extern_MergeZen();
                }

                sAll.Stop();

                MainMenuInterfaceToggle(true);

                Utils.PrintTimeInfo("mergeZenTime", sAll.Elapsed.Ticks);


                toolStripMenuItemMerge.Enabled = true;
                OrbisNeu.form.compileWorldToolStrip.Enabled = OrbisNeu.form.IsWorldCanBeCompiled();
                toolStripMenuResetWorld.Enabled = true;

                openFileDialog.Multiselect = false;

                Imports.Stack_PushString("autoCompileWorldLight");
                int autoCompile = Imports.Extern_GetSetting();

                if (autoCompile == 1)
                {
                    OrbisNeu.compWorldWin.OnWorldCompile();


                }
            }

            
        }

        private void toolStripMenuItem9_Click(object sender, EventArgs e)
        {

            DialogResult res = MessageBox.Show(Localizator.Get("askReset"), Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

            if (res == DialogResult.OK)
            {
                OrbisNeu.form.MainMenuInterfaceToggle(false);
                currentWorldName = "";
                UpdateSpacerCaption(currentWorldName);
                ResetInterface();
                Imports.Extern_ResetWorld();
                OrbisNeu.form.MainMenuInterfaceToggle(true);
            }

           
            
        }

        private void toolStripMenuItemMergeMesh_Click(object sender, EventArgs e)
        {
            openFileDialog.Filter = Constants.FILE_FILTER_OPEN_MESH;

            Imports.Stack_PushString("meshPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());

            openFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);

            openFileDialog.RestoreDirectory = true;
            openFileDialog.FileName = String.Empty;
            openFileDialog.Multiselect = true;

            if (openFileDialog.ShowDialog(this) == DialogResult.OK)
            {






                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(openFileDialog.FileName))));
                Imports.Stack_PushString("meshPath");
                Imports.Extern_SetSettingStr();


                Stopwatch sAll = new Stopwatch();
                sAll.Start();

                MainMenuInterfaceToggle(false);

                foreach (string filePath in openFileDialog.FileNames)
                {



                    Stopwatch s = new Stopwatch();
                    s.Start();

                    string fileNameCurrent = Path.GetFileName(filePath).ToUpper();

                    if (!fileNameCurrent.EndsWith(".3DS"))
                    {
                        continue;
                    }

                    OrbisNeu.form.AddText(fileNameCurrent + " " + Localizator.Get("isLoading"), Color.FromArgb(255, 255, 0, 0));

                    currentWorldName = fileNameCurrent;

                    Imports.Stack_PushString(filePath);
                    Imports.Extern_MergeMesh();

                    s.Stop();


                    Utils.PrintTimeInfo("loadMeshTime", s.Elapsed.Ticks);
                }


                MainMenuInterfaceToggle(true);
                sAll.Stop();

                OrbisNeu.form.AddText("==============");
                Utils.PrintTimeInfo("loadMeshTimeAll", sAll.Elapsed.Ticks);

                Imports.Stack_PushString("CS_IAI_ME_ME");
                Imports.Extern_PlaySound();

            }

            openFileDialog.Multiselect = false;
        }

        private void saveUncZenToolStrip_Click(object sender, EventArgs e)
        {
            if (currentWorldName.Length == 0)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_MESSAGE_ERROR_0"));
                Imports.Extern_PrintRed();
                return;
            }


            if (Imports.Extern_CheckBadVisuals() == 1)
            {
                DialogResult result = MessageBox.Show(
                          Localizator.Get("CHECK_EMPTY_VISUALS_SAFE"),
                          Localizator.Get("groupBoxInfo"),

                          MessageBoxButtons.YesNo,
                          MessageBoxIcon.Information,
                          MessageBoxDefaultButton.Button1,
                          MessageBoxOptions.DefaultDesktopOnly
                    );

                if (result == DialogResult.No)
                {
                    return;
                }

                Application.DoEvents();
            }

            saveFileDialog.Filter = Constants.FILE_FILTER_SAVE_ZEN_UNC;


            Imports.Stack_PushString("zenzPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());

            saveFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);
            saveFileDialog.RestoreDirectory = true;
            saveFileDialog.FilterIndex = 0;
            //Console.WriteLine(openFileDialog1.InitialDirectory);

            if (currentWorldName.Contains("_VOBS_"))
            {
                currentWorldName = currentWorldName.Replace("_VOBS_", "");
            }

            string zenName = Utils.GetZenName(currentWorldName);


            //Path.GetFileName(currentWorldName.Replace(".zen", "").Replace(".ZEN", ""));


            if (!Utils.IsValidFileName(zenName, out string err))
            {
                Imports.Stack_PushString(Localizator.Get("WIN_MESSAGE_ERROR_2"));
                Imports.Extern_PrintRed();

                MessageBox.Show(this, err, Localizator.Get("WIN_MESSAGE_ERROR_2"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            //zenName = Utils.CorrectZenName(zenName);
            saveFileDialog.FileName = "_VOBS_" + zenName;

            if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
            {

                Imports.Stack_PushString(Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(saveFileDialog.FileName))));
                Imports.Stack_PushString("zenzPath");
                Imports.Extern_SetSettingStr();


                Imports.Stack_PushString(Utils.FixPath((saveFileDialog.FileName)));
                Imports.Stack_PushString("openLastZenPath");
                Imports.Extern_SetSettingStr();

                string filePath = saveFileDialog.FileName;
                string selectedFileName = Path.GetFileName(saveFileDialog.FileName);

                Stopwatch s = new Stopwatch();
                s.Start();


                // ConsoleEx.WriteLineGreen(selectedFileName + " " + Localizator.Get("IS_SAVING"));
                OrbisNeu.form.AddText(selectedFileName + " " + Localizator.Get("IS_SAVING"));

                Imports.Stack_PushString(filePath);
                Imports.Stack_PushInt(1); // the option of how to sort the polys, 1 here for the sake of generality
                Imports.Extern_SaveWorld(1);

                s.Stop();

                Utils.PrintTimeInfo("saveVobsTime", s.Elapsed.Ticks);


            }
        }

        private void toolStripMenuExtractMesh_Click(object sender, EventArgs e)
        {
            if (currentWorldName.Length == 0)
            {
                Imports.Stack_PushString(Localizator.Get("WIN_MESSAGE_ERROR_0"));
                Imports.Extern_PrintRed();
                return;
            }

            saveFileDialog.Filter = Constants.FILE_FILTER_SAVE_ONLY_MESH;


            Imports.Stack_PushString("meshPath");
            Imports.Extern_GetSettingStr();
            string path = Utils.FixPath(Imports.Stack_PeekString());

            saveFileDialog.InitialDirectory = Utils.GetInitialDirectory(path);
            saveFileDialog.RestoreDirectory = true;
            saveFileDialog.FilterIndex = 0;

            string zenName = Utils.GetZenName(currentWorldName);

            //ConsoleEx.WriteLineRed(zenName);
            zenName = zenName.Replace(".ZEN", ".MSH");

            if (!Utils.IsValidFileName(zenName, out string err))
            {
                Imports.Stack_PushString(Localizator.Get("WIN_MESSAGE_ERROR_2"));
                Imports.Extern_PrintRed();

                MessageBox.Show(this, err, Localizator.Get("WIN_MESSAGE_ERROR_2"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            saveFileDialog.FileName = zenName;

            if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
            {


                string pathSave = Utils.FixPath(Path.GetDirectoryName(Utils.FixPath(saveFileDialog.FileName)));

                string selectedPath = Utils.FixPath(Path.GetFullPath(saveFileDialog.FileName));
                string appDirectory = Utils.FixPath(Path.GetDirectoryName(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath)))) + Constants.FILE_PATH_SAVE_VOB_MESH;

                //Console.WriteLine(selectedPath);
                //Console.WriteLine(appDirectory);

                if (!selectedPath.StartsWith(appDirectory, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(Localizator.Get("MSG_COMMON_FILE_PATH_SAVE_LOCATION_MESH"));
                    return;
                }


                string filePath = saveFileDialog.FileName;
                string selectedFileName = Path.GetFileName(saveFileDialog.FileName);

                Stopwatch s = new Stopwatch();
                s.Start();


                // ConsoleEx.WriteLineGreen(selectedFileName + " " + Localizator.Get("IS_SAVING"));
                OrbisNeu.form.AddText(selectedFileName + " " + Localizator.Get("IS_SAVING"));

                Imports.Stack_PushString(filePath);

                Imports.Extern_SaveMesh();

                s.Stop();

                string timeSpend = string.Format("{0:HH:mm:ss.fff}", new DateTime(s.Elapsed.Ticks));
                OrbisNeu.form.AddText(Localizator.Get("saveMeshTime") + " (" + timeSpend + ")", Color.Green);
                ConsoleEx.WriteLineGreen(Localizator.Get("saveMeshTime") + " (" + timeSpend + ")");

            }
        }
    }
}
