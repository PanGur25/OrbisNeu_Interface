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
    // The list of vobs under the cursor
    public partial class MainForm
    {
        private static ToolStripDropDown pickMenu;

        // Overlap pick menu (engine: SpacerApp::TryShowPickMenu). Stack protocol (LIFO):
        // count pushed last, rows last-to-first; one row = "addr|name|visual|dist m".
        [DllExport]
        public static void ShowPickMenu()
        {
            int count = Imports.Stack_PeekInt();

            ConsoleEx.WriteLineGreen("[PICK] ShowPickMenu: count=" + count);

            if (count <= 0)
                return;

            var rows = new string[count];

            for (int i = 0; i < count; i++)
                rows[i] = Imports.Stack_PeekString();

            var menu = new ToolStripDropDown();

            for (int i = 0; i < count; i++)
            {
                string[] parts = rows[i].Split('|');

                if (parts.Length < 4)
                    continue;

                string name = parts[1];
                string visual = parts[2];
                string label = name.Length > 0 ? name + "  " + visual : visual;

                if (label.Length == 0)
                    label = "?";

                var item = new ToolStripMenuItem(label + "   " + parts[3] + " m");
                item.Tag = parts[0];
                item.Click += PickMenuItem_Click;
                item.MouseEnter += PickMenuItem_Hover;
                menu.Items.Add(item);
            }

            if (menu.Items.Count == 0)
            {
                ConsoleEx.WriteLineGreen("[PICK] ShowPickMenu: no valid rows");
                return;
            }

            // the engine asks IsClickBlocked, so there are no map picks while the menu is open
            pickMenu = menu;
            menu.Closed += PickMenu_Closed;
            menu.MouseLeave += PickMenu_HoverOff;

            ConsoleEx.WriteLineGreen("[PICK] menu shown: " + menu.Items.Count);

            menu.Show(Cursor.Position);
        }

        private static void PickMenuItem_Click(object sender, EventArgs e)
        {
            var item = sender as ToolStripMenuItem;

            if (item != null && item.Tag != null)
            {
                ConsoleEx.WriteLineGreen("[PICK] menu selected: " + item.Tag);
                Imports.Extern_SelectVobFromMenu(Convert.ToUInt32(item.Tag));
            }
        }

        private static void PickMenuItem_Hover(object sender, EventArgs e)
        {
            var item = sender as ToolStripMenuItem;

            if (item != null && item.Tag != null)
                Imports.Extern_PickMenuHover(Convert.ToUInt32(item.Tag));
        }

        private static void PickMenu_HoverOff(object sender, EventArgs e)
        {
            Imports.Extern_PickMenuHover(0);
        }

        private static void PickMenu_Closed(object sender, EventArgs e)
        {
            Imports.Extern_PickMenuClosed();
        }
    }
}
