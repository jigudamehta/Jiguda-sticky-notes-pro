using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>Hidden window that receives the global hotkeys.</summary>
    public class HotkeyWindow : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const int MOD_ALT = 0x0001;
        private const int MOD_CONTROL = 0x0002;
        private const int MOD_SHIFT = 0x0004;
        private const int MOD_WIN = 0x0008;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int modifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        public event EventHandler HotkeyNew;
        public event EventHandler HotkeyManage;
        public event EventHandler HotkeyToggle;
        public event EventHandler HotkeyBackup;
        public event EventHandler HotkeySync;
        public event EventHandler HotkeyGuide;

        private const int IdNew = 1;
        private const int IdManage = 2;
        private const int IdToggle = 3;
        private const int IdBackup = 4;
        private const int IdSync = 5;
        private const int IdGuide = 6;

        private bool[] registered = new bool[8];

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
        }

        public void Register(AppSettings settings)
        {
            UnregisterAll();
            if (!settings.HotkeysEnabled) return;
            registered[IdNew] = RegisterOne(IdNew, settings.HotkeyNew, "new note");
            registered[IdManage] = RegisterOne(IdManage, settings.HotkeyManage, "manage notes");
            registered[IdToggle] = RegisterOne(IdToggle, settings.HotkeyToggle, "show/hide notes");
            registered[IdBackup] = RegisterOne(IdBackup, settings.HotkeyBackup, "back up now");
            registered[IdSync] = RegisterOne(IdSync, settings.HotkeySync, "sync now");
            registered[IdGuide] = RegisterOne(IdGuide, settings.HotkeyGuide, "quick guide");
        }

        public void UnregisterAll()
        {
            if (Handle == IntPtr.Zero) return;
            for (int id = 1; id < registered.Length; id++)
            {
                if (registered[id]) UnregisterHotKey(Handle, id);
                registered[id] = false;
            }
        }

        private static int Modifiers(string code, out string key)
        {
            int mods = 0;
            key = "";
            if (string.IsNullOrEmpty(code)) return 0;
            string[] parts = code.Split(':');
            string m = parts.Length > 0 ? parts[0] : "";
            key = parts.Length > 1 ? parts[1] : "";
            if (m.IndexOf('S') >= 0) mods |= MOD_SHIFT;
            if (m.IndexOf('W') >= 0) mods |= MOD_WIN;
            if (m.IndexOf('C') >= 0) mods |= MOD_CONTROL;
            if (m.IndexOf('A') >= 0) mods |= MOD_ALT;
            return mods;
        }

        private static int KeyCode(string name)
        {
            if (string.IsNullOrEmpty(name)) return 0;
            name = name.Trim().ToUpperInvariant();
            if (name.Length == 1)
            {
                char c = name[0];
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) return (int)c;
                if (c == ' ') return 0x20;
            }
            if (name.StartsWith("F"))
            {
                int n;
                if (int.TryParse(name.Substring(1), out n) && n >= 1 && n <= 24) return 0x6F + n;
            }
            if (name == "HOME") return 0x24;
            if (name == "END") return 0x23;
            if (name == "INSERT") return 0x2D;
            if (name == "DELETE") return 0x2E;
            return 0;
        }

        private bool RegisterOne(int id, string combo, string label)
        {
            string key;
            int mods = Modifiers(combo, out key);
            int vk = KeyCode(key);
            if (vk == 0 || mods == 0)
            {
                Log.Write("Hotkey for " + label + " is incomplete: " + combo);
                return false;
            }

            // If the exact combination is taken, keep the key and try the
            // usual alternatives before giving up.
            int[] fallbacks = new int[] { mods, mods | MOD_SHIFT, mods | MOD_CONTROL | MOD_SHIFT };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                if (RegisterHotKey(Handle, id, fallbacks[i], vk))
                {
                    if (i > 0) Log.Write("Hotkey " + combo + " for " + label + " was taken; using a fallback.");
                    return true;
                }
            }
            Log.Write("No hotkey could be registered for " + label + " (" + combo + ").");
            return false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == IdNew && HotkeyNew != null) HotkeyNew(this, EventArgs.Empty);
                else if (id == IdManage && HotkeyManage != null) HotkeyManage(this, EventArgs.Empty);
                else if (id == IdToggle && HotkeyToggle != null) HotkeyToggle(this, EventArgs.Empty);
                else if (id == IdBackup && HotkeyBackup != null) HotkeyBackup(this, EventArgs.Empty);
                else if (id == IdSync && HotkeySync != null) HotkeySync(this, EventArgs.Empty);
                else if (id == IdGuide && HotkeyGuide != null) HotkeyGuide(this, EventArgs.Empty);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                for (int id = 1; id < registered.Length; id++)
                {
                    if (registered[id]) UnregisterHotKey(Handle, id);
                }
                DestroyHandle();
            }
        }
    }
}
