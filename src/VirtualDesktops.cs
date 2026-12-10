using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace StickiesClone
{
    /// <summary>
    /// Keeps note windows on the virtual desktop the user is currently
    /// looking at, so a note behaves as if it were present on all desktops.
    /// Uses the Windows virtual-desktop COM API (no third-party package).
    ///
    /// The COM work runs on a background helper thread: Explorer can stop
    /// answering at any time, and a call made from the UI thread would freeze
    /// every note window with it.
    /// </summary>
    public static class VirtualDesktops
    {
        [ComImport, Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B"),
            InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IVirtualDesktopManager
        {
            bool IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow);
            Guid GetWindowDesktopId(IntPtr topLevelWindow);
            void MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
        }

        [ComImport, Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A")]
        private class VirtualDesktopManagerClass { }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        private static readonly object gate = new object();
        private static IntPtr[] wanted = new IntPtr[0];
        private static Thread worker;
        private static string lastError;

        /// <summary>
        /// Asks the helper to keep these windows on the current desktop. This
        /// only copies handles and starts the helper once; it never waits for
        /// the shell.
        /// </summary>
        public static void Request(ICollection<NoteForm> forms)
        {
            if (forms == null || forms.Count == 0) return;

            IntPtr[] handles = new IntPtr[forms.Count];
            int count = 0;
            foreach (NoteForm f in forms)
            {
                if (f == null || f.IsDisposed || !f.Visible) continue;
                handles[count++] = f.Handle;
            }
            if (count == 0) return;
            if (count != handles.Length) Array.Resize(ref handles, count);

            lock (gate)
            {
                wanted = handles;
                if (worker == null)
                {
                    worker = new Thread(Loop);
                    worker.IsBackground = true;
                    worker.Name = "Stickies virtual desktops";
                    worker.SetApartmentState(ApartmentState.STA);
                    worker.Start();
                }
            }
        }

        private static void Loop()
        {
            IVirtualDesktopManager manager;
            try
            {
                manager = (IVirtualDesktopManager)new VirtualDesktopManagerClass();
            }
            catch (Exception ex)
            {
                NoteError(ex);            // no virtual-desktop API here: stay quiet
                return;
            }

            while (true)
            {
                Thread.Sleep(1500);

                IntPtr[] handles;
                lock (gate) { handles = wanted; }
                if (handles.Length == 0) continue;

                bool usable = true;
                for (int i = 0; i < handles.Length && usable; i++)
                {
                    usable = KeepOnCurrentDesktop(manager, handles[i]);
                }
                if (!usable)
                {
                    // Explorer restarted or the API vanished; stop quietly.
                    try { Marshal.ReleaseComObject(manager); } catch { }
                    return;
                }
            }
        }

        /// <summary>Returns false when the COM object can no longer be used.</summary>
        private static bool KeepOnCurrentDesktop(IVirtualDesktopManager manager, IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return true;

            try
            {
                if (manager.IsWindowOnCurrentVirtualDesktop(hwnd)) return true;

                // The foreground window is on the desktop being looked at; the
                // shell window is a reliable fallback when it is not a normal
                // top-level window (full screen apps, cloaked windows).
                Guid desktop = Guid.Empty;
                if (!TryDesktopOf(manager, GetForegroundWindow(), ref desktop) &&
                    !TryDesktopOf(manager, GetShellWindow(), ref desktop))
                {
                    return true;
                }

                manager.MoveWindowToDesktop(hwnd, ref desktop);
                return true;
            }
            catch (COMException ex)
            {
                NoteError(ex);
                // RPC_E_DISCONNECTED / bad object: give up on this session.
                return ex.ErrorCode != unchecked((int)0x80010108);
            }
            catch (InvalidCastException ex)
            {
                NoteError(ex);
                return false;
            }
            catch (Exception ex)
            {
                NoteError(ex);
                return true;
            }
        }

        private static bool TryDesktopOf(IVirtualDesktopManager manager, IntPtr hwnd, ref Guid desktop)
        {
            if (hwnd == IntPtr.Zero) return false;
            try
            {
                desktop = manager.GetWindowDesktopId(hwnd);
                return desktop != Guid.Empty;
            }
            catch (Exception)
            {
                // Some windows (the task switcher, full-screen games) are not
                // attached to a desktop; that is normal, not an error.
                return false;
            }
        }

        /// <summary>Logs each distinct problem once, so a dead shell cannot flood the log.</summary>
        private static void NoteError(Exception ex)
        {
            string message = ex == null ? "" : ex.Message;
            lock (gate)
            {
                if (message == lastError) return;
                lastError = message;
            }
            Log.Write("Virtual desktop: " + message);
        }
    }
}
