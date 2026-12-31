using SpacerUnion.Common;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SpacerUnion
{
    // Several selected vobs: the window shows only what all of them have, and only what the user has changed is applied
    public partial class ObjectsWindow
    {
        static int groupCount;           // 0: one vob
        static bool isFillingField;      // the window itself writes into its fields, not the user

        static bool IsGroupShown { get { return groupCount > 0; } }

        // The number of the vobs, their class if it is the same, the names of what is common. "!": the values are different
        [DllExport]
        public static void ShowGroupProps()
        {
            string[] lines = Imports.Stack_PeekString().Split('\n');
            ObjectsWindow win = OrbisNeu.propWin;
            TreeView tree = win.treeViewProp;

            if (props.Count == 0 || lines.Length < 2)
            {
                return;
            }

            groupCount = int.Parse(lines[0]);

            HashSet<string> common = new HashSet<string>(lines.Skip(2).Where(x => x.Length > 0));
            string selected = lastSelectedNodeName;

            tree.BeginUpdate();
            blockUpdateLastNodeName = true;

            foreach (CProperty prop in props)
            {
                prop.isTouched = false;
                prop.differs = prop.differed = common.Contains("!" + prop.Name);

                if (prop.differs || common.Contains(prop.Name))
                {
                    prop.ownNode.Text = prop.Name + ": " + prop.ShowValue();
                }
                else
                {
                    prop.ownNode.Remove();
                }
            }

            // the inner folders come after the outer ones
            foreach (FolderEntry folder in folders.Values.Reverse())
            {
                if (folder.node != null && folder.node.Nodes.Count == 0)
                {
                    folder.node.Remove();
                }
            }

            tree.Nodes[0].Text = Localizator.Get("GROUP_SELECTED") + ": " + groupCount + (lines[1].Length > 0 ? ", " + lines[1] : "");

            if (props.Any(x => x.Name == "contains" && x.ownNode.TreeView == null))
            {
                vobHasContainer = false;
                win.buttonOpenContainer.Enabled = false;
            }

            // the box is the one of a single vob
            EnableTab(win.tabControlProps.TabPages[1], false);
            win.buttonBbox.Enabled = false;

            CProperty field = props.FirstOrDefault(x => x.Name == selected && x.ownNode.TreeView != null);

            win.HideAllInput();
            tree.SelectedNode = field != null ? field.ownNode : tree.Nodes[0];
            win.ShowField(tree.SelectedNode);

            blockUpdateLastNodeName = false;
            win.buttonApplyOnVob.Enabled = false;
            tree.EndUpdate();
        }

        // The user has given a value: from now on it is the one of all the vobs
        static void Touch(CProperty prop)
        {
            if (IsGroupShown)
            {
                prop.isTouched = true;
                prop.differs = false;
            }
        }

        // There is no value which would be right for all, so the field is empty
        void ClearFieldIfDiffers(CProperty prop)
        {
            if (!prop.differs)
            {
                return;
            }

            if (prop.type == TPropEditType.PETbool || prop.type == TPropEditType.PETenum)
            {
                comboBoxPropsEnum.SelectedIndex = -1;
            }
            else if (prop.type != TPropEditType.PETvec3 && prop.type != TPropEditType.PETcolor)
            {
                textBoxString.Text = String.Empty;
            }
        }

        void RestoreGroupField(CProperty prop)
        {
            prop.value = prop.backup_value;
            prop.isTouched = false;
            prop.differs = prop.differed;
            prop.ownNode.Text = prop.Name + ": " + prop.ShowValue();
            ShowField(prop.ownNode);
            buttonApplyOnVob.Enabled = props.Any(x => x.isTouched);
        }

        void ApplyToGroup()
        {
            StringBuilder changes = new StringBuilder();

            foreach (CProperty prop in props.Where(x => x.isTouched))
            {
                string value = prop.value.Trim();

                if (prop.Name == "vobName" && (value.Contains(' ') || value.Length > 0 && !Utils.IsOnlyLatin(value)))
                {
                    MessageBox.Show(Localizator.Get(value.Contains(' ') ? "ERROR_NAME_CANT_CONTAIN_SPACE" : "FORM_ENTER_BAD_STRING_INPUT"));
                    return;
                }

                if ((prop.Name == "color" || prop.Name == "fogColor") && !SetColorPanelColor(value))
                {
                    return;
                }

                // an emptied number is no number
                if (value.Length == 0 && prop.type != TPropEditType.PETstring)
                {
                    continue;
                }

                changes.Append(prop.Name + "=" + value + "\n");
            }

            buttonApplyOnVob.Enabled = false;

            if (changes.Length == 0)
            {
                return;
            }

            int count = groupCount;

            Imports.Stack_PushString(changes.ToString());
            Imports.Extern_ApplyGroupProps();

            Utils.AddInfoUserAction("[*]: " + Localizator.Get("WIN_INFO_SHOW_ACTION_PROPS_CHANGED") + ". "
                + Localizator.Get("GROUP_SELECTED") + ": " + count, Color.ForestGreen);
        }
    }
}
