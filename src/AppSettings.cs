using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace StickiesClone
{
    public class AppSettings
    {
        private static readonly object saveLock = new object();

        public int BackupIntervalMinutes = 60;
        public int BackupRetention = 20;
        public string BackupFolder = "";
        public bool StartHidden = false;
        public bool DefaultTopMost = true;

        // --- Desktop / notes ------------------------------------------------
        public bool ConfirmNoteClosure = true;
        public bool ClickOneNoteShowsAll = true;
        public bool SnapNotes = true;
        public int SnapDistance = 10;
        public int SnapGap = 2;
        public string DoubleClickTitle = "rollup";   // rollup, maximize, none
        public bool RolledDifferentPositions = true;
        public bool LockPreventsMove = false;
        public bool OpaqueWhenEditing = true;
        public bool SnapBackTransparent = true;
        public bool PreventOffscreen = true;
        public bool ShowTaskbarButton = true;
        public bool ShowOnAllDesktops = true;
        public string TrayClickAction = "menu";      // menu, new, toggle
        public int TitleHeight = 30;
        public int DefaultNoteWidth = 300;
        public int DefaultNoteHeight = 260;
        public double DefaultOpacity = 1.0;
        public int ClosedNotesToKeep = 50;

        // --- Alerts ---------------------------------------------------------
        public int WakeTomorrowHour = 0;
        public int WakeTomorrowMinute = 1;
        public bool PreventDuplicateRecurring = true;
        public bool DefaultPlaySoundOnWake = true;
        public string WakeSound = "Dong";
        public bool DefaultTriggerAlarmOnWake = true;
        public string OnTopOnWakeMode = "copy";      // copy, on, off
        public bool SoundingAlarmPlaySound = true;
        public string SoundingAlarmSound = "Dong";
        public bool AlarmLoop = true;
        public bool AlarmJiggle = true;
        public bool AlarmFlash = true;

        // --- Hotkeys: modifier letters S/W/C/A plus a key name -------------
        public string HotkeyNew = "CA:N";
        public string HotkeyManage = "CA:M";
        public string HotkeyToggle = "CA:H";
        public string HotkeyBackup = "CA:B";
        public string HotkeySync = "CA:S";
        public string HotkeyGuide = "CA:G";
        public bool HotkeysEnabled = true;

        public int DefaultColour = unchecked((int)0xFFFFF9B1);
        public bool FirstRun = true;
        public bool TrayTipShown = false;

        // --- Manage notes section limits ------------------------------------
        // 0 means "no limit". These only limit what is listed in Manage notes;
        // nothing is deleted automatically.
        public int MaxActiveNotes = 0;
        public int MaxSleepingNotes = 0;
        public int MaxRecurringNotes = 0;
        public int MaxClosedNotes = 0;
        public int MaxCalendarNotes = 0;

        // --- Cloud sync ----------------------------------------------------
        // "off", "folder" (OneDrive/Dropbox/Drive/network share) or "webdav"
        public string SyncMode = "off";
        public string SyncFolder = "";
        public string SyncUrl = "";
        public string SyncUser = "";
        public string SyncPasswordEnc = "";
        public int SyncIntervalMinutes = 0;
        public bool SyncOnStart = false;
        public bool SyncOnExit = false;
        public string SyncLastRun = "";
        public string SyncLastResult = "";

        public static AppSettings Load(string path)
        {
            if (!File.Exists(path)) return new AppSettings();
            try
            {
                XmlSerializer ser = new XmlSerializer(typeof(AppSettings));
                using (FileStream fs = File.OpenRead(path))
                {
                    AppSettings s = (AppSettings)ser.Deserialize(fs);
                    if (s == null) return new AppSettings();
                    if (s.BackupRetention < 1) s.BackupRetention = 1;
                    if (s.BackupIntervalMinutes < 0) s.BackupIntervalMinutes = 0;
                    if (s.SyncIntervalMinutes < 0) s.SyncIntervalMinutes = 0;
                    if (string.IsNullOrEmpty(s.SyncMode)) s.SyncMode = "off";
                    if (s.MaxActiveNotes < 0) s.MaxActiveNotes = 0;
                    if (s.MaxSleepingNotes < 0) s.MaxSleepingNotes = 0;
                    if (s.MaxRecurringNotes < 0) s.MaxRecurringNotes = 0;
                    if (s.MaxClosedNotes < 0) s.MaxClosedNotes = 0;
                    if (s.MaxCalendarNotes < 0) s.MaxCalendarNotes = 0;
                    return s;
                }
            }
            catch (Exception ex)
            {
                Log.Write("Could not read settings: " + ex.Message);
                return new AppSettings();
            }
        }

        public void Save(string path)
        {
            lock (saveLock)
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                XmlSerializer ser = new XmlSerializer(typeof(AppSettings));
                using (FileStream fs = new FileStream(tmp, FileMode.Create, FileAccess.Write))
                {
                    ser.Serialize(fs, this);
                }
                if (File.Exists(path))
                {
                    try { File.Replace(tmp, path, null); }
                    catch
                    {
                        File.Copy(tmp, path, true);
                        try { File.Delete(tmp); } catch { }
                    }
                }
                else
                {
                    File.Move(tmp, path);
                }
            }
        }

        public string SyncPassword
        {
            get { return Unprotect(SyncPasswordEnc); }
            set { SyncPasswordEnc = Protect(value); }
        }

        /// <summary>
        /// Encrypts with the current Windows account (DPAPI), so a synced or
        /// copied settings file does not carry the password in the clear.
        /// </summary>
        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(plain);
                byte[] enc = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
                return Convert.ToBase64String(enc);
            }
            catch (Exception ex)
            {
                Log.Write("Could not encrypt the sync password: " + ex.Message);
                return "";
            }
        }

        public static string Unprotect(string encoded)
        {
            if (string.IsNullOrEmpty(encoded)) return "";
            try
            {
                byte[] enc = Convert.FromBase64String(encoded);
                byte[] data = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(data);
            }
            catch
            {
                // Written by another Windows account: ask for it again.
                return "";
            }
        }
    }
}
