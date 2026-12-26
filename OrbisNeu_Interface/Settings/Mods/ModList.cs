using System;
using System.Collections.Generic;
using System.Text;

namespace SpacerUnion.Common
{
    // An archive of a mod in the list of the settings.
    public class ModItem
    {
        public string Path = "";    // from the folder of the game: Data\ModVDF\My.mod
        public bool Enabled;

        public string Name
        {
            get { return Path.Substring(Path.LastIndexOf('\\') + 1); }
        }
    }

    // The list as one line of orbisneu.ini: "+" before a mod which is on, "-" before one which is off.
    // The editor reads the same line at its start, see src/mods/Mods.cpp of OrbisNeu_Union.
    public static class ModList
    {
        public const string Key = "modList";

        private const char Divider = '|';   // no file name may have it

        public static List<ModItem> Parse(string line)
        {
            List<ModItem> list = new List<ModItem>();

            foreach (string part in (line ?? "").Split(Divider))
            {
                string text = part.Trim();

                if (text.Length < 2 || (text[0] != '+' && text[0] != '-'))
                {
                    continue;
                }

                Add(list, text.Substring(1), text[0] == '+');
            }

            return list;
        }

        public static string Format(List<ModItem> list)
        {
            StringBuilder line = new StringBuilder();

            foreach (ModItem item in list)
            {
                if (line.Length != 0)
                {
                    line.Append(Divider);
                }

                line.Append(item.Enabled ? '+' : '-').Append(item.Path);
            }

            return line.ToString();
        }

        // Returns false if the mod is in the list already.
        public static bool Add(List<ModItem> list, string path, bool enabled)
        {
            if (list.Exists(delegate(ModItem item) { return string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase); }))
            {
                return false;
            }

            list.Add(new ModItem { Path = path, Enabled = enabled });
            return true;
        }

        public static int CountEnabled(List<ModItem> list)
        {
            return list.FindAll(delegate(ModItem item) { return item.Enabled; }).Count;
        }

        // The path from the folder of the game, or null if the file lies somewhere else.
        public static string FromGameFolder(string gameFolder, string file)
        {
            string folder = gameFolder.TrimEnd('\\') + "\\";

            return file.StartsWith(folder, StringComparison.OrdinalIgnoreCase) ? file.Substring(folder.Length) : null;
        }
    }
}
