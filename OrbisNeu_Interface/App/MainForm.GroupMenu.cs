using SpacerUnion.Common;
using System;
using System.Windows.Forms;

namespace SpacerUnion
{
    // The menu "Group": what can be done with several selected vobs besides moving them
    public partial class MainForm
    {
        // The place in the array is the number of the action in the core, see GroupActions.h there
        private static readonly string[] groupActions =
        {
            "GROUP_SAME", "GROUP_CHILDREN", "GROUP_HIDE", "GROUP_SHOW", "GROUP_ALIGN_X", "GROUP_ALIGN_Y", "GROUP_ALIGN_Z"
        };

        private readonly ToolStripMenuItem groupMenu = new ToolStripMenuItem();

        private void AddGroupMenu()
        {
            for (int i = 0; i < groupActions.Length; i++)
            {
                int action = i;

                if (i == 2 || i == 4) groupMenu.DropDownItems.Add(new ToolStripSeparator());

                var item = new ToolStripMenuItem { Name = groupActions[i] };
                item.Click += delegate { Imports.Extern_GroupAction(action); };
                groupMenu.DropDownItems.Add(item);
            }

            menuStripTopMain.Items.Insert(menuStripTopMain.Items.IndexOf(ToolStripMenuWorld) + 1, groupMenu);
        }

        private void UpdateGroupMenu()
        {
            groupMenu.Text = Localizator.Get("GROUP_MENU");

            foreach (ToolStripItem item in groupMenu.DropDownItems)
            {
                if (item is ToolStripMenuItem) item.Text = Localizator.Get(item.Name);
            }
        }
    }
}
