using System;
using System.Collections.Generic;
using System.IO;

namespace StickiesClone
{
    public class BackupInfo
    {
        public string FilePath;
        public DateTime When;
        public long Size;
        public string Kind;

        public string FileName
        {
            get { return Path.GetFileName(FilePath); }
        }

        public string KindLabel
        {
            get
            {
                if (Kind == "manual") return "Manual";
                if (Kind == "prerestore") return "Before restore";
                if (Kind == "preimport") return "Before import";
                if (Kind == "presync") return "Before sync";
                return "Automatic";
            }
        }
    }

    /// <summary>
    /// Copies of notes.xml, taken automatically and on demand. Restoring first
    /// takes a safety copy so a mistake is always recoverable.
    /// </summary>
    public class BackupService
    {
        private AppSettings settings;

        /// <summary>Persists the live store before a copy is taken.</summary>
        public Action EnsureSaved;

        public BackupService(AppSettings settings)
        {
            this.settings = settings;
        }

        public string Dir
        {
            get
            {
                if (!string.IsNullOrEmpty(settings.BackupFolder)) return settings.BackupFolder;
                return AppPaths.DefaultBackupDir;
            }
        }

        public string CreateBackup(bool manual)
        {
            return CreateBackup(manual, null);
        }

        public string CreateBackup(bool manual, string kind)
        {
            return CreateBackup(manual, kind, true);
        }

        /// <summary>
        /// Writes a timestamped copy. Pass <paramref name="ensureSaved"/> false
        /// when the caller already saved on the UI thread (background timers
        /// must not touch the live store).
        /// </summary>
        public string CreateBackup(bool manual, string kind, bool ensureSaved)
        {
            try
            {
                if (ensureSaved && EnsureSaved != null) EnsureSaved();
                if (!File.Exists(AppPaths.DataFile)) return null;

                string dir = Dir;
                Directory.CreateDirectory(dir);

                string prefix = kind;
                if (string.IsNullOrEmpty(prefix)) prefix = manual ? "manual" : "auto";

                string baseName = prefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string dest = Path.Combine(dir, baseName + ".xml");
                int n = 2;
                while (File.Exists(dest))
                {
                    dest = Path.Combine(dir, baseName + "-" + n + ".xml");
                    n++;
                }

                // Copy to a .part name and rename only when complete, so an
                // interrupted copy (a cloud folder that went away) can never
                // leave a half-written file that looks like a real backup.
                string part = dest + ".part";
                try
                {
                    File.Copy(AppPaths.DataFile, part, true);
                    File.Move(part, dest);
                }
                catch
                {
                    try { File.Delete(part); } catch { }
                    throw;
                }

                Prune();
                Log.Write("Backup created: " + dest);
                return dest;
            }
            catch (Exception ex)
            {
                Log.Write("Backup failed: " + ex.Message);
                return null;
            }
        }

        public List<BackupInfo> List()
        {
            List<BackupInfo> result = new List<BackupInfo>();
            try
            {
                if (!Directory.Exists(Dir)) return result;
                string[] files = Directory.GetFiles(Dir, "*.xml");
                for (int i = 0; i < files.Length; i++)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(files[i]);
                        BackupInfo b = new BackupInfo();
                        b.FilePath = files[i];
                        b.When = fi.LastWriteTime;
                        b.Size = fi.Length;
                        b.Kind = "auto";
                        string name = fi.Name;
                        if (name.StartsWith("manual-", StringComparison.OrdinalIgnoreCase)) b.Kind = "manual";
                        else if (name.StartsWith("prerestore-", StringComparison.OrdinalIgnoreCase)) b.Kind = "prerestore";
                        else if (name.StartsWith("preimport-", StringComparison.OrdinalIgnoreCase)) b.Kind = "preimport";
                        else if (name.StartsWith("presync-", StringComparison.OrdinalIgnoreCase)) b.Kind = "presync";
                        result.Add(b);
                    }
                    catch { }
                }
                result.Sort(delegate (BackupInfo a, BackupInfo b) { return b.When.CompareTo(a.When); });
            }
            catch (Exception ex)
            {
                Log.Write("Backup list failed: " + ex.Message);
            }
            return result;
        }

        /// <summary>
        /// Lists backups for a window, but gives up after a few seconds so an
        /// offline cloud folder cannot freeze Restore or Backup &amp; sync.
        /// Returns null when the folder did not answer in time.
        /// </summary>
        public List<BackupInfo> ListWithTimeout(int milliseconds)
        {
            List<BackupInfo> found = null;
            System.Threading.Thread thread = new System.Threading.Thread(
                (System.Threading.ThreadStart)delegate { found = List(); });
            thread.IsBackground = true;
            thread.Name = "Stickies backup list";
            thread.Start();
            if (!thread.Join(milliseconds)) return null;
            return found;
        }

        /// <summary>Deletes only automatic backups beyond the retention count.</summary>
        public void Prune()
        {
            try
            {
                if (settings.BackupRetention < 1) return;
                if (!Directory.Exists(Dir)) return;

                List<BackupInfo> autos = new List<BackupInfo>();
                string[] files = Directory.GetFiles(Dir, "auto-*.xml");
                for (int i = 0; i < files.Length; i++)
                {
                    FileInfo fi = new FileInfo(files[i]);
                    BackupInfo b = new BackupInfo();
                    b.FilePath = fi.FullName;
                    b.When = fi.LastWriteTime;
                    b.Kind = "auto";
                    autos.Add(b);
                }
                autos.Sort(delegate (BackupInfo a, BackupInfo b) { return b.When.CompareTo(a.When); });
                for (int i = settings.BackupRetention; i < autos.Count; i++)
                {
                    try { File.Delete(autos[i].FilePath); }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Log.Write("Backup prune failed: " + ex.Message);
            }
        }
    }
}
