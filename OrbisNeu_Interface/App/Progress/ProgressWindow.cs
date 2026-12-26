using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion
{
    /// <summary>
    /// An ordinary small window in the lower right corner of the editor: what is being done in the title, and a progress bar. It never takes the focus.
    /// </summary>
    internal sealed class ProgressWindow : Form
    {
        private const int Margin_ = 16;
        private const int TickMs = 50;

        // short work ends before the window would appear, so it does not flash
        private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(250);

        private readonly ProgressState state;
        private readonly Timer timer = new Timer();
        private readonly ProgressBar bar = new ProgressBar();

        private RECT placedAt;
        private bool isInFront;

        public ProgressWindow(ProgressState state)
        {
            this.state = state;

            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.Manual;
            ControlBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(380, 44);

            bar.SetBounds(12, 12, 356, 20);
            bar.Style = ProgressBarStyle.Continuous;

            Controls.Add(bar);

            CreateHandle();

            timer.Interval = TickMs;
            timer.Tick += (s, e) => UpdateFromState();
            timer.Start();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_NOACTIVATE = 0x08000000;
                const int WS_EX_TOOLWINDOW = 0x00000080;

                CreateParams result = base.CreateParams;
                result.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
                return result;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        private void UpdateFromState()
        {
            ProgressState.Snapshot now = state.Read();

            if (!now.IsOpen)
            {
                if (Visible)
                {
                    Hide();
                    state.SetWindowShown(false);
                }

                return;
            }

            if (!Visible && DateTime.UtcNow - now.OpenedAt < Delay) return;

            if (!Visible) bar.Value = 0;

            ShowValues(now);

            if (!Visible)
            {
                BackColor = Theme.BgPanel;
                placedAt = new RECT();
                isInFront = false;
                Place(now.MainWindow);
                Show();
                state.SetWindowShown(true);
            }

            Place(now.MainWindow);
            KeepInFront(now.MainWindow);
        }

        private void ShowValues(ProgressState.Snapshot now)
        {
            if (Text != now.Title) Text = now.Title;
            MoveBar(now.Percent);
        }

        /// <summary>The work goes on in jumps, the bar catches up with it smoothly</summary>
        private void MoveBar(int percent)
        {
            const int Share = 4; // a quarter of the way in every tick

            int way = percent - bar.Value;

            if (way < 0) bar.Value = percent; // the next work has begun
            else if (way > 0) bar.Value += (way + Share - 1) / Share;
        }

        /// <summary>Follows the editor, but stays where the user has dragged it as long as the editor does not move</summary>
        private void Place(IntPtr mainWindow)
        {
            RECT area;

            if (IsIconic(mainWindow) || !GetWindowRect(mainWindow, out area))
            {
                Rectangle screen = Screen.PrimaryScreen.WorkingArea;
                area = new RECT { Left = screen.Left, Top = screen.Top, Right = screen.Right, Bottom = screen.Bottom };
            }

            if (area.Equals(placedAt)) return;

            placedAt = area;

            // a maximized window is a little larger than its screen
            Rectangle visible = Rectangle.Intersect(
                Rectangle.FromLTRB(area.Left, area.Top, area.Right, area.Bottom),
                Screen.FromHandle(mainWindow).WorkingArea);

            Location = new Point(visible.Right - Width - Margin_, visible.Bottom - Height - Margin_);
        }

        /// <summary>Above the windows of the editor, but not above other programs</summary>
        private void KeepInFront(IntPtr mainWindow)
        {
            const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10;
            const uint Flags = SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE;
            IntPtr topmost = new IntPtr(-1), notTopmost = new IntPtr(-2);

            IntPtr active = GetForegroundWindow();
            uint activeProcess, ownProcess;
            GetWindowThreadProcessId(active, out activeProcess);
            GetWindowThreadProcessId(mainWindow, out ownProcess);
            bool editorIsActive = activeProcess == ownProcess;

            if (editorIsActive == isInFront) return;

            isInFront = editorIsActive;
            SetWindowPos(Handle, editorIsActive ? topmost : notTopmost, 0, 0, 0, 0, Flags);

            if (!editorIsActive && active != IntPtr.Zero) SetWindowPos(Handle, active, 0, 0, 0, 0, Flags);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    }
}
