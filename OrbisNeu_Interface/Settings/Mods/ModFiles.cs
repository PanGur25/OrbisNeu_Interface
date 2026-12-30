using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // Files of the mods: choosing them and bringing them into the folder of the game
    internal static class ModFiles
    {
        private const string ModFolder = "Data\\ModVDF";
        private const string OwnArchive = "OrbisNeu.mod";

        private static string GameFolder
        {
            get { return Path.GetDirectoryName(Application.StartupPath); } // the exe lies in "system"
        }

        public static bool Exists(string path)
        {
            return File.Exists(Path.Combine(GameFolder, path));
        }

        // Paths from the folder of the game
        public static List<string> Choose(Form owner)
        {
            List<string> paths = new List<string>();

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                string folder = Path.Combine(GameFolder, ModFolder);

                dialog.Filter = Localizator.Get("MODS_FILES") + " (*.mod;*.vdf)|*.mod;*.vdf";
                dialog.InitialDirectory = Directory.Exists(folder) ? folder : GameFolder;
                dialog.Multiselect = true;
                dialog.RestoreDirectory = true;

                if (dialog.ShowDialog(owner) != DialogResult.OK)
                {
                    return paths;
                }

                foreach (string file in dialog.FileNames)
                {
                    if (string.Equals(Path.GetFileName(file), OwnArchive, StringComparison.OrdinalIgnoreCase))
                    {
                        continue; // the editor itself, it works already
                    }

                    string path = ModList.FromGameFolder(GameFolder, file) ?? CopyIntoGame(owner, file);

                    if (path != null)
                    {
                        paths.Add(path);
                    }
                }
            }

            return paths;
        }

        // The game opens archives only inside of its own folder.
        private static string CopyIntoGame(Form owner, string file)
        {
            string path = Path.Combine(ModFolder, Path.GetFileName(file));
            string target = Path.Combine(GameFolder, path);
            string question = string.Format(Localizator.Get(File.Exists(target) ? "MODS_REPLACE" : "MODS_COPY"), Path.GetFileName(file), ModFolder);

            if (MessageBox.Show(owner, question, Localizator.Get("confirmation"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
            {
                return null;
            }

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
                return path;
            }
            catch (Exception e)
            {
                if (!(e is IOException) && !(e is UnauthorizedAccessException))
                {
                    throw;
                }

                // for example, a mod which is connected now is in use and can't be replaced
                MessageBox.Show(owner, e.Message, Path.GetFileName(file), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }
    }
}
