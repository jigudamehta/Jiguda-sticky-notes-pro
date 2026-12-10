using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Jiguda's Stickies Setup")]
[assembly: AssemblyDescription("Installs and removes Jiguda's Stickies")]
[assembly: AssemblyProduct("Jiguda's Stickies")]
[assembly: AssemblyCompany("Jiguda")]
[assembly: AssemblyCopyright("Copyright (c) Jiguda")]
[assembly: AssemblyVersion("1.7.0.1")]
[assembly: AssemblyFileVersion("1.7.0.1")]

namespace JigudasInstaller
{
    /// <summary>
    /// Small self-contained setup program. The application exe and its icon
    /// are embedded as resources by build.ps1, so this one file installs the
    /// app on any Windows PC without a package manager or an SDK.
    /// </summary>
    internal static class Program
    {
        private const string AppExe = "JigudasStickies.exe";
        private const string AppName = "Jiguda's Stickies";
        private const string Version = "1.7.0.1";
        private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\JigudasStickies";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (args.Length > 0 && string.Equals(args[0], "--uninstall", StringComparison.OrdinalIgnoreCase))
            {
                string quietTarget = InstallLocation();
                if (!string.IsNullOrEmpty(quietTarget)) Uninstall(quietTarget);
                return;
            }
            Application.Run(new SetupForm());
        }

        private static string InstallLocation()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key))
                {
                    return k == null ? "" : (k.GetValue("InstallLocation", "") as string) ?? "";
                }
            }
            catch { return ""; }
        }

        private static void WriteRegistry(string target, string uninstaller, bool startWithWindows)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key))
            {
                k.SetValue("DisplayName", AppName);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", "Jiguda");
                k.SetValue("DisplayIcon", target);
                k.SetValue("InstallLocation", Path.GetDirectoryName(target));
                k.SetValue("UninstallString", "\"" + uninstaller + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" --uninstall");
                k.SetValue("NoModify", 1);
                k.SetValue("NoRepair", 1);
            }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (startWithWindows) k.SetValue("JigudasStickies", "\"" + target + "\"");
                else k.DeleteValue("JigudasStickies", false);
            }
        }

        private static string UninstallerPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
            return Path.Combine(dir, "Uninstall.exe");
        }

        private static void Shortcut(string path, string target, string description, string icon)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(dir)) return;
                Directory.CreateDirectory(dir);
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                Type t = shell.GetType();
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
                t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
                t.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { "" });
                t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
                t.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
                if (!string.IsNullOrEmpty(icon))
                    t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { icon + ",0" });
                t.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch (Exception ex)
            {
                Log("Shortcut not created at " + path + ": " + ex.Message);
            }
        }

        private static void Log(string text)
        {
            try
            {
                string p = Path.Combine(Path.GetTempPath(), "jigudas-stickies-install.log");
                File.AppendAllText(p, DateTime.Now.ToString("s") + "  " + text + Environment.NewLine);
            }
            catch { }
        }

        private static string[] ShortcutPaths()
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string commonDesktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
            string start = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", AppName);
            string commonStart = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs", AppName);
            string taskbar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            return new string[] {
                Path.Combine(desktop, AppName + ".lnk"),
                Path.Combine(commonDesktop, AppName + ".lnk"),
                Path.Combine(start, AppName + ".lnk"),
                Path.Combine(commonStart, AppName + ".lnk"),
                Path.Combine(taskbar, AppName + ".lnk")
            };
        }

        private static void WriteResource(string name, string path)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new FileNotFoundException("Missing embedded resource: " + name);
                using (FileStream f = new FileStream(path, FileMode.Create, FileAccess.Write))
                {
                    byte[] buf = new byte[32768];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0) f.Write(buf, 0, n);
                }
            }
        }

        private static void Install(string dir, bool desktop, bool startMenu, bool taskbar, bool runAtStart, bool launch)
        {
            Directory.CreateDirectory(dir);
            string target = Path.Combine(dir, AppExe);
            WriteResource("JigudasStickies.exe", target);

            string self = Application.ExecutablePath;
            string uninstall = Path.Combine(dir, "Uninstall.exe");
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(uninstall), StringComparison.OrdinalIgnoreCase))
                File.Copy(self, uninstall, true);

            string iconPath = Path.Combine(Path.GetTempPath(), "jigudas-stickies-icon.ico");
            WriteResource("app.ico", iconPath);

            string[] links = ShortcutPaths();
            if (desktop) Shortcut(links[0], target, "Jiguda's Stickies", target);
            if (startMenu)
            {
                Shortcut(links[2], target, "Jiguda's Stickies", target);
                Shortcut(links[3], target, "Jiguda's Stickies", target);
            }
            if (taskbar) Shortcut(links[4], target, "Jiguda's Stickies", target);

            WriteRegistry(target, uninstall, runAtStart);
            Log("Installed " + target);

            if (launch)
            {
                System.Diagnostics.Process.Start(target);
            }
        }

        private static void Uninstall(string dir)
        {
            if (!string.IsNullOrEmpty(dir))
            {
                foreach (string p in ShortcutPaths())
                {
                    try { if (File.Exists(p)) File.Delete(p); } catch { }
                }
                string[] files = { Path.Combine(dir, AppExe), Path.Combine(dir, "Uninstall.exe") };
                foreach (string f in files)
                {
                    try { if (File.Exists(f)) File.Delete(f); } catch { }
                }
                try { if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir); }
                catch { }
            }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                    if (k != null) k.DeleteValue("JigudasStickies", false);
                Registry.CurrentUser.DeleteSubKey(Key, false);
            }
            catch { }
            Log("Uninstalled " + dir);
        }

        private class SetupForm : Form
        {
            private TextBox destination;
            private CheckBox desktop;
            private CheckBox startMenu;
            private CheckBox taskbar;
            private CheckBox runAtStart;
            private CheckBox launch;
            private Label status;

            public SetupForm()
            {
                Text = "Install " + AppName;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                StartPosition = FormStartPosition.CenterScreen;
                MinimizeBox = false;
                MaximizeBox = false;
                ClientSize = new Size(520, 430);
                Font = new Font("Segoe UI", 9F);

                Label title = new Label();
                title.Text = AppName;
                title.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
                title.SetBounds(20, 16, 480, 32);
                Controls.Add(title);

                Label sub = new Label();
                sub.Text = "Installs the app, a desktop icon, Start Menu entry and optionally start with Windows.";
                sub.SetBounds(22, 50, 480, 20);
                Controls.Add(sub);

                Label l = new Label();
                l.Text = "Install folder:";
                l.SetBounds(22, 86, 460, 20);
                Controls.Add(l);

                destination = new TextBox();
                destination.SetBounds(22, 108, 400, 24);
                destination.Text = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", AppName);
                Controls.Add(destination);

                Button browse = new Button();
                browse.Text = "...";
                browse.SetBounds(430, 106, 40, 27);
                browse.Click += delegate
                {
                    using (FolderBrowserDialog d = new FolderBrowserDialog())
                    {
                        d.Description = "Choose the install folder";
                        d.SelectedPath = destination.Text;
                        if (d.ShowDialog(this) == DialogResult.OK) destination.Text = d.SelectedPath;
                    }
                };
                Controls.Add(browse);

                desktop = Box("Desktop shortcut", 148, true);
                startMenu = Box("Start Menu entry (all apps and your menu)", 176, true);
                taskbar = Box("Taskbar shortcut", 204, true);
                runAtStart = Box("Start with Windows", 232, false);
                launch = Box("Run the app when installation finishes", 260, true);

                Button install = new Button();
                install.Text = "Install";
                install.SetBounds(22, 310, 110, 32);
                install.Click += delegate
                {
                    try
                    {
                        Install(destination.Text.Trim(), desktop.Checked, startMenu.Checked,
                            taskbar.Checked, runAtStart.Checked, launch.Checked);
                        status.Text = "Installed to " + destination.Text.Trim();
                        MessageBox.Show(this, "Installation complete.", AppName,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Could not install:\n" + ex.Message, AppName,
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };
                Controls.Add(install);

                Button uninstall = new Button();
                uninstall.Text = "Uninstall";
                uninstall.SetBounds(142, 310, 110, 32);
                uninstall.Click += delegate
                {
                    string where = InstallLocation();
                    if (string.IsNullOrEmpty(where)) where = destination.Text.Trim();
                    if (MessageBox.Show(this, "Remove " + AppName + " from this PC?", AppName,
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                    Uninstall(where);
                    status.Text = "Uninstalled.";
                };
                Controls.Add(uninstall);

                Button close = new Button();
                close.Text = "Close";
                close.SetBounds(400, 310, 90, 32);
                close.DialogResult = DialogResult.Cancel;
                Controls.Add(close);

                status = new Label();
                status.Text = "Notes and settings are kept in %APPDATA%\\JigudasStickies.";
                status.SetBounds(22, 362, 480, 40);
                Controls.Add(status);

                CancelButton = close;
            }

            private CheckBox Box(string text, int y, bool check)
            {
                CheckBox c = new CheckBox();
                c.Text = text;
                c.Checked = check;
                c.SetBounds(26, y, 460, 22);
                Controls.Add(c);
                return c;
            }
        }
    }
}
