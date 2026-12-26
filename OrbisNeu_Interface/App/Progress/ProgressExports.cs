using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion
{
    /// <summary>
    /// The window with the progress of long work (loading, saving, compiling), for the C++ part.
    /// The engine works in the thread of the interface and blocks it, so this window has its own thread.
    /// The functions only write down what has to be shown, the window reads it by its timer.
    /// </summary>
    internal static class ProgressExports
    {
        private static readonly ProgressState State = new ProgressState();
        private static Thread thread;

        [DllExport]
        public static void ShowProgress()
        {
            Open(Imports.Stack_PeekString());
        }

        [DllExport]
        public static void SetProgressPercent(int percent)
        {
            State.SetPercent(percent);
        }

        [DllExport]
        public static void CloseProgress()
        {
            Close();
        }

        // For the interface itself: an exported function is there only for the C++ part, a call from C# does not find it
        internal static void Open(string title)
        {
            StartThread();
            State.Open(title, OrbisNeu.form.Handle);
        }

        internal static void Close()
        {
            State.Close();
        }

        private static void StartThread()
        {
            if (thread != null) return;

            thread = new Thread(() =>
            {
                using (new ProgressWindow(State)) Application.Run();
            });
            thread.Name = "Progress window";
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }
    }
}
