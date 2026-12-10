using System;
using System.IO;

namespace StickiesClone
{
    /// <summary>All on-disk locations used by the app.</summary>
    public static class AppPaths
    {
        public static string Root
        {
            get
            {
                string r = Environment.GetEnvironmentVariable(Brand.HomeVariable);
                if (string.IsNullOrEmpty(r))
                    r = Environment.GetEnvironmentVariable(Brand.LegacyHomeVariable);

                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                // Portable mode: a portable.txt next to the exe means every
                // note, setting, backup and sound lives in that one folder.
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                bool portable = File.Exists(Path.Combine(baseDir, Brand.PortableMarker));

                if (string.IsNullOrEmpty(r))
                {
                    if (portable)
                    {
                        r = Path.Combine(baseDir, "Data");
                    }
                    else
                    {
                        r = Path.Combine(appData, Brand.DataFolderName);
                        MigrateOldProfile(r, Path.Combine(appData, "StickiesClone"));
                    }
                }

                Directory.CreateDirectory(r);
                return r;
            }
        }

        /// <summary>
        /// A profile from the old "Stickies Clone" name is copied over once, so
        /// notes and backups made before the rename are not lost.
        /// </summary>
        private static void MigrateOldProfile(string newRoot, string oldRoot)
        {
            try
            {
                if (Directory.Exists(newRoot)) return;
                if (!Directory.Exists(oldRoot)) return;
                CopyFolder(oldRoot, newRoot);
                Log.Write("Moved the old Stickies Clone profile to " + newRoot);
            }
            catch (Exception ex)
            {
                Log.Write("Could not move the old profile: " + ex.Message);
            }
        }

        private static void CopyFolder(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            }
            foreach (string dir in Directory.GetDirectories(source))
            {
                CopyFolder(dir, Path.Combine(destination, Path.GetFileName(dir)));
            }
        }

        /// <summary>True when this copy keeps all of its data next to the exe.</summary>
        public static bool IsPortable
        {
            get
            {
                return File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Brand.PortableMarker));
            }
        }

        public static string DataFile
        {
            get { return Path.Combine(Root, "notes.xml"); }
        }

        public static string SettingsFile
        {
            get { return Path.Combine(Root, "settings.xml"); }
        }

        public static string DefaultBackupDir
        {
            get { return Path.Combine(Root, "Backups"); }
        }

        public static string SoundsDir
        {
            get { return Path.Combine(Root, "Sounds"); }
        }

        public static string LogFile
        {
            get { return Path.Combine(Root, "jigudas-stickies.log"); }
        }
    }
}
