using System;
using System.Collections.Generic;
using System.Text;

namespace SpacerUnion.Common
{
    // The list as one line of orbisneu.ini, the items are divided by "|":
    //
    //     +path      an archive which is on
    //     -path      an archive which is off
    //     *path      an archive which is on itself, but its folder is off
    //     >11Title   a folder begins; first digit: it is on, second one: it is unfolded
    //     <          the folder ends
    //
    // The editor reads the same line and takes only the items with "+", see src/mods/Mods.cpp of OrbisNeu_Union.
    public static class ModList
    {
        public const string Key = "modList";

        private const char Divider = '|';   // no file name may have it

        public static List<ModNode> Parse(string line)
        {
            List<ModNode> list = new List<ModNode>();
            Stack<List<ModNode>> open = new Stack<List<ModNode>>();
            open.Push(list);

            foreach (string part in (line ?? "").Split(Divider))
            {
                string text = part.Trim();

                if (text == "<")
                {
                    if (open.Count > 1)
                    {
                        open.Pop();
                    }
                }
                else if (text.Length > 3 && text[0] == '>')
                {
                    ModNode folder = ModNode.NewFolder(text.Substring(3));
                    folder.Enabled = text[1] == '1';
                    folder.Expanded = text[2] == '1';
                    open.Peek().Add(folder);
                    open.Push(folder.Children);
                }
                else if (text.Length > 1 && (text[0] == '+' || text[0] == '-' || text[0] == '*') && !Has(list, text.Substring(1)))
                {
                    open.Peek().Add(ModNode.NewArchive(text.Substring(1), text[0] != '-'));
                }
            }

            return list;
        }

        public static string Format(List<ModNode> list)
        {
            StringBuilder line = new StringBuilder();
            Write(line, list, true);
            return line.ToString();
        }

        private static void Write(StringBuilder line, List<ModNode> list, bool parentsAreOn)
        {
            foreach (ModNode node in list)
            {
                if (line.Length != 0)
                {
                    line.Append(Divider);
                }

                if (!node.IsFolder)
                {
                    line.Append(!node.Enabled ? '-' : parentsAreOn ? '+' : '*').Append(node.Path);
                    continue;
                }

                line.Append('>').Append(node.Enabled ? '1' : '0').Append(node.Expanded ? '1' : '0').Append(node.Title);
                Write(line, node.Children, parentsAreOn && node.Enabled);
                line.Append(Divider).Append('<');
            }
        }

        public static bool Has(List<ModNode> list, string path)
        {
            return list.Exists(delegate(ModNode node)
            {
                return node.IsFolder ? Has(node.Children, path) : string.Equals(node.Path, path, StringComparison.OrdinalIgnoreCase);
            });
        }

        // Archives which will really be loaded: they are on together with all their folders.
        public static int CountEnabled(List<ModNode> list)
        {
            int count = 0;

            foreach (ModNode node in list)
            {
                if (node.Enabled)
                {
                    count += node.IsFolder ? CountEnabled(node.Children) : 1;
                }
            }

            return count;
        }

        // The list in which the node lies, or null if it is not here.
        public static List<ModNode> FindOwner(List<ModNode> list, ModNode node)
        {
            if (list.Contains(node))
            {
                return list;
            }

            foreach (ModNode folder in list)
            {
                List<ModNode> owner = folder.IsFolder ? FindOwner(folder.Children, node) : null;

                if (owner != null)
                {
                    return owner;
                }
            }

            return null;
        }

        // Puts the node before another one, or at the end of the target list if "before" is null.
        // Returns false if nothing has to change: a folder cannot go into itself.
        public static bool Move(List<ModNode> list, ModNode node, List<ModNode> target, ModNode before)
        {
            if (before == node || (node.IsFolder && OwnsList(node, target)))
            {
                return false;
            }

            FindOwner(list, node).Remove(node);
            target.Insert(before == null ? target.Count : target.IndexOf(before), node);
            return true;
        }

        private static bool OwnsList(ModNode folder, List<ModNode> target)
        {
            return folder.Children == target
                || folder.Children.Exists(delegate(ModNode child) { return child.IsFolder && OwnsList(child, target); });
        }

        // An archive leaves the list. A folder is only dissolved: its contents take its place.
        public static void Remove(List<ModNode> list, ModNode node)
        {
            List<ModNode> owner = FindOwner(list, node);
            int index = owner.IndexOf(node);

            owner.RemoveAt(index);

            if (node.IsFolder)
            {
                owner.InsertRange(index, node.Children);
            }
        }

        // Without the characters which would break the line of the ini file. Empty: the name is not good.
        public static string CleanTitle(string title)
        {
            StringBuilder clean = new StringBuilder();

            foreach (char c in title ?? "")
            {
                if (c != Divider && c != ';' && c != '=' && c != '"' && !char.IsControl(c))
                {
                    clean.Append(c);
                }
            }

            return clean.ToString().Trim();
        }

        // The path from the folder of the game, or null if the file lies somewhere else.
        public static string FromGameFolder(string gameFolder, string file)
        {
            string folder = gameFolder.TrimEnd('\\') + "\\";

            return file.StartsWith(folder, StringComparison.OrdinalIgnoreCase) ? file.Substring(folder.Length) : null;
        }
    }
}
