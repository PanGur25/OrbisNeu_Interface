using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // The mod list as a tree. The check mark works only on its square, lines are carried to another place with the mouse.
    // The dragging is done by hand: that of Windows Forms needs OLE in the thread of the game.
    public class ModTreeView : TreeView
    {
        private const int WmPaint = 0x000F;
        private const int WmLButtonDblClk = 0x0203;
        private const int TvmSetExtendedStyle = 0x112C;
        private const int TvsExDoubleBuffer = 0x0004;

        private TreeNode pressed;       // the line under the mouse button
        private Point pressedAt;
        private bool dragging;
        private DropPlace drop;
        private DragGhost ghost;        // the carried line at the mouse
        private Color oldColor;

        // Where the carried line will land
        private class DropPlace
        {
            public TreeNode Line;       // null: the end of the whole list
            public bool Inside;         // into the folder "Line"; otherwise before or after it
            public bool After;
        }

        public event Action<ModNode, List<ModNode>, ModNode> MoveRequested;    // what, into which list, before which node

        // The list at the top of the tree, set by the owner
        public List<ModNode> Mods;

        public ModTreeView()
        {
            CheckBoxes = true;
            LabelEdit = true;
            HideSelection = false;
            ShowLines = false;
            FullRowSelect = true;
            ShowNodeToolTips = true;
        }

        public ModNode SelectedMod
        {
            get { return SelectedNode == null ? null : (ModNode)SelectedNode.Tag; }
        }

        // Windows changes the mark at a double click, but Windows Forms does not notice it: the mark on the screen
        // and the one in the list would differ. A double click on the square works as two single ones.
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmLButtonDblClk)
            {
                int place = unchecked((int)(long)m.LParam);

                if (HitTest((short)(place & 0xFFFF), (short)(place >> 16)).Location == TreeViewHitTestLocations.StateImage)
                {
                    m.Msg = 0x0201; // WM_LBUTTONDOWN
                }
            }

            base.WndProc(ref m);

            if (m.Msg == WmPaint && drop != null)
            {
                DrawDrop();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SendMessage(Handle, TvmSetExtendedStyle, (IntPtr)TvsExDoubleBuffer, (IntPtr)TvsExDoubleBuffer); // no flicker
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            TreeViewHitTestInfo hit = HitTest(e.Location);

            // The left button selects by itself. Done here, the click would already hit a selected line and begin its renaming
            if (e.Button == MouseButtons.Right)
            {
                SelectedNode = hit.Node;
            }

            pressed = e.Button == MouseButtons.Left
                && (hit.Location == TreeViewHitTestLocations.Label || hit.Location == TreeViewHitTestLocations.RightOfLabel) ? hit.Node : null;
            pressedAt = e.Location;
        }

        // Windows does not send ordinary movements of the mouse while its own waiting for a drag is over, only this event is sure
        protected override void OnItemDrag(ItemDragEventArgs e)
        {
            base.OnItemDrag(e);

            if (e.Button == MouseButtons.Left && pressed != null)
            {
                BeginCarry();
            }
        }

        private void BeginCarry()
        {
            if (dragging)
            {
                return;
            }

            dragging = true;
            Capture = true;
            Focus(); // for Esc

            oldColor = pressed.ForeColor;
            pressed.ForeColor = Theme.FgMuted; // its old place

            ghost = new DragGhost(pressed.Text, Font);
            ghost.Follow(Cursor.Position, true);
            ghost.Show(FindForm());
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (pressed != null && !dragging && (e.Button & MouseButtons.Left) != 0
                && (Math.Abs(e.X - pressedAt.X) > SystemInformation.DragSize.Width || Math.Abs(e.Y - pressedAt.Y) > SystemInformation.DragSize.Height))
            {
                BeginCarry();
            }

            if (dragging)
            {
                ScrollAtEdge(e.Y);
                ShowDrop(FindPlace(e.Location));
                ghost.Follow(PointToScreen(e.Location), drop != null);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            DropPlace place = dragging ? drop : null;
            ModNode node = pressed == null ? null : (ModNode)pressed.Tag;

            StopDragging();

            if (place != null && node != null)
            {
                RequestMove(node, place);
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            if (dragging && !Capture)
            {
                StopDragging();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (dragging && e.KeyCode == Keys.Escape)
            {
                StopDragging();
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        private void StopDragging()
        {
            bool was = dragging;

            if (ghost != null)
            {
                pressed.ForeColor = oldColor;
                ghost.Dispose();
                ghost = null;
            }

            pressed = null;
            dragging = false;
            ShowDrop(null);
            Cursor = Cursors.Default;

            if (was)
            {
                Capture = false;
            }
        }

        private void ScrollAtEdge(int y)
        {
            TreeNode top = TopNode;

            if (top == null)
            {
                return;
            }

            if (y < ItemHeight / 2 && top.PrevVisibleNode != null)
            {
                TopNode = top.PrevVisibleNode;
            }
            else if (y > ClientSize.Height - ItemHeight / 2 && top.NextVisibleNode != null)
            {
                TopNode = top.NextVisibleNode;
            }
        }

        // The middle of a folder: into it. The upper and the lower part of a line: before and after it.
        private DropPlace FindPlace(Point at)
        {
            TreeNode line = GetNodeAt(at);

            if (line == null)
            {
                return ClientRectangle.Contains(at) ? new DropPlace { After = true } : null;
            }

            ModNode node = (ModNode)line.Tag;

            if (((ModNode)pressed.Tag).Contains(node))
            {
                return null;
            }

            float part = (at.Y - line.Bounds.Top) / (float)Math.Max(1, ItemHeight);

            if (node.IsFolder && part > 0.25f && (part < 0.75f || line.IsExpanded))
            {
                return new DropPlace { Line = line, Inside = true };
            }

            return new DropPlace { Line = line, After = part >= 0.5f };
        }

        private void RequestMove(ModNode node, DropPlace place)
        {
            List<ModNode> target = Mods;
            ModNode before = null;

            if (place.Line != null && place.Inside)
            {
                target = ((ModNode)place.Line.Tag).Children;
            }
            else if (place.Line != null)
            {
                ModNode line = (ModNode)place.Line.Tag;

                target = ModList.FindOwner(Mods, line);

                int index = target.IndexOf(line) + (place.After ? 1 : 0);

                // the line itself may lie there: then the next one
                if (index < target.Count && target[index] == node)
                {
                    index++;
                }

                before = index < target.Count ? target[index] : null;
            }

            if (MoveRequested != null)
            {
                MoveRequested(node, target, before);
            }
        }

        private void ShowDrop(DropPlace place)
        {
            if (dragging)
            {
                Cursor = place == null ? Cursors.No : Cursors.Hand;
            }

            if (drop == null && place == null
                || drop != null && place != null && drop.Line == place.Line && drop.Inside == place.Inside && drop.After == place.After)
            {
                return;
            }

            drop = place;
            Invalidate();
        }

        // The mark is a part of every painting: it stays when the list paints itself anew
        private void DrawDrop()
        {
            const int Dot = 4;

            using (Graphics graphics = CreateGraphics())
            using (Pen pen = new Pen(Theme.Accent, 2))
            using (Brush solid = new SolidBrush(Theme.Accent))
            using (Brush pale = new SolidBrush(Color.FromArgb(70, Theme.Accent)))
            {
                int left = 2;
                int y;

                if (drop.Line == null)
                {
                    TreeNode last = LastVisible();
                    y = last == null ? 1 : last.Bounds.Bottom;
                }
                else
                {
                    Rectangle line = drop.Line.Bounds;

                    if (drop.Inside)
                    {
                        Rectangle folder = new Rectangle(line.Left - 2, line.Top + 1, ClientSize.Width - line.Left, line.Height - 2);
                        graphics.FillRectangle(pale, folder);
                        graphics.DrawRectangle(pen, folder);
                        return;
                    }

                    left = line.Left;
                    y = drop.After ? line.Bottom : line.Top;
                }

                y = Math.Max(Dot, Math.Min(y, ClientSize.Height - Dot));
                graphics.FillRectangle(solid, left - Dot, y - Dot, 2 * Dot, 2 * Dot);
                graphics.DrawLine(pen, left, y, ClientSize.Width - 2, y);
            }
        }

        private TreeNode LastVisible()
        {
            TreeNode last = Nodes.Count == 0 ? null : Nodes[Nodes.Count - 1];

            while (last != null && last.IsExpanded && last.Nodes.Count != 0)
            {
                last = last.Nodes[last.Nodes.Count - 1];
            }

            return last;
        }
    }
}
