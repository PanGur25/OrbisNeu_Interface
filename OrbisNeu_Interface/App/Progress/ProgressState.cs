using System;
using System.Threading;

namespace SpacerUnion
{
    /// <summary>What the progress window has to show. Written by the thread of the editor, read by the thread of the window.</summary>
    internal sealed class ProgressState
    {
        internal struct Snapshot
        {
            public bool IsOpen;
            public DateTime OpenedAt;
            public string Title;
            public int Percent;
            public IntPtr MainWindow;
        }

        private readonly object gate = new object();
        private bool isWindowShown;
        private Snapshot now = new Snapshot { Title = "" };

        public void Open(string title, IntPtr mainWindow)
        {
            lock (gate)
            {
                if (!now.IsOpen) now.OpenedAt = DateTime.UtcNow;

                now.IsOpen = true;
                now.Title = title;
                now.Percent = 0;
                now.MainWindow = mainWindow;
            }
        }

        public void SetPercent(int percent)
        {
            lock (gate) now.Percent = Math.Max(0, Math.Min(percent, 100));
        }

        /// <summary>Waits until the window has disappeared: what is clicked while it can be seen does not count</summary>
        public void Close()
        {
            const int LongestWaitMs = 200;

            lock (gate)
            {
                now.IsOpen = false;
                if (isWindowShown) Monitor.Wait(gate, LongestWaitMs);
            }
        }

        public void SetWindowShown(bool shown)
        {
            lock (gate)
            {
                isWindowShown = shown;
                Monitor.PulseAll(gate);
            }
        }

        public Snapshot Read()
        {
            lock (gate) return now;
        }
    }
}
