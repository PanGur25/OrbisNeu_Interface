using System.Collections.Generic;

namespace SpacerUnion.Common
{
    // One line of the mod list: an archive or a folder with other lines.
    // The folders exist only in the list, the files stay where they are.
    public class ModNode
    {
        public string Path = "";    // an archive, from the folder of the game: Data\ModVDF\My.mod
        public string Title = "";   // a folder
        public bool Enabled = true;
        public bool Expanded = true;
        public List<ModNode> Children;  // null: an archive

        public bool IsFolder
        {
            get { return Children != null; }
        }

        public string Name
        {
            get { return IsFolder ? Title : Path.Substring(Path.LastIndexOf('\\') + 1); }
        }

        public static ModNode NewArchive(string path, bool enabled)
        {
            return new ModNode { Path = path, Enabled = enabled };
        }

        public static ModNode NewFolder(string title)
        {
            return new ModNode { Title = title, Children = new List<ModNode>() };
        }

        // True for the folder itself as well
        public bool Contains(ModNode node)
        {
            return node == this || (IsFolder && Children.Exists(delegate(ModNode child) { return child.Contains(node); }));
        }
    }
}
