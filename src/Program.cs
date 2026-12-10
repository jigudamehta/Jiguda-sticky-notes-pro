using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace StickiesClone
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool selftest = false;
            bool smoke = false;
            bool manage = false;
            bool settings = false;
            bool uismoke = false;
            string uismokeOut = null;
            bool shots = false;
            string shotsOut = null;
            bool printtest = false;
            string printtestOut = null;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--selftest", StringComparison.OrdinalIgnoreCase)) selftest = true;
                    if (string.Equals(args[i], "--smoke", StringComparison.OrdinalIgnoreCase)) smoke = true;
                    if (string.Equals(args[i], "--manage", StringComparison.OrdinalIgnoreCase)) manage = true;
                    if (string.Equals(args[i], "--settings", StringComparison.OrdinalIgnoreCase)) settings = true;
                    if (string.Equals(args[i], "--uismoke", StringComparison.OrdinalIgnoreCase))
                    {
                        uismoke = true;
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) uismokeOut = args[i + 1];
                    }
                    if (string.Equals(args[i], "--printtest", StringComparison.OrdinalIgnoreCase))
                    {
                        printtest = true;
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) printtestOut = args[i + 1];
                    }
                    if (string.Equals(args[i], "--screenshots", StringComparison.OrdinalIgnoreCase))
                    {
                        shots = true;
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) shotsOut = args[i + 1];
                    }
                    string arg = args[i];
                    if ((arg.EndsWith(".stt", StringComparison.OrdinalIgnoreCase) ||
                         arg.EndsWith(".ssk", StringComparison.OrdinalIgnoreCase)) && File.Exists(arg))
                    {
                        Environment.SetEnvironmentVariable("JIGUDAS_STICKIES_OPEN_FILE", arg);
                    }
                }
            }

            if (selftest) return SelfTest.Run();
            if (uismoke) return UiSmoke.Run(uismokeOut);
            if (shots) return UiSmoke.RunShots(shotsOut);
            if (printtest) return PrintTest.Run(printtestOut);

            if (smoke)
            {
                // Full startup against a throw-away profile, then exit by timer.
                // A caller may pre-seed STICKIESCLONE_HOME to test a profile.
                if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("STICKIESCLONE_HOME")))
                {
                    string dir = Path.Combine(Path.GetTempPath(),
                        "jigudas-stickies-smoke-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                    Environment.SetEnvironmentVariable("STICKIESCLONE_HOME", dir);
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object sender, ThreadExceptionEventArgs e)
            {
                Log.Write("Unhandled UI exception: " + e.Exception);
                if (!smoke)
                {
                    MessageBox.Show("Something went wrong:\n\n" + e.Exception.Message +
                        "\n\nDetails were written to:\n" + AppPaths.LogFile,
                        Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            AppDomain.CurrentDomain.UnhandledException += delegate (object sender, UnhandledExceptionEventArgs e)
            {
                Log.Write("Unhandled exception: " + e.ExceptionObject);
            };

            bool created;
            // A smoke run is a throw-away test instance, so it uses its own
            // mutex and can start even while the real app is running.
            string mutexName = smoke ? Brand.MutexName + ".smoke" : Brand.MutexName;
            using (Mutex mutex = new Mutex(true, mutexName, out created))
            {
                if (!created)
                {
                    if (!smoke)
                    {
                        MessageBox.Show(Brand.Name + " is already running.\n" +
                            "Look for its icon in the notification area.",
                            Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return 0;
                }

                try
                {
                    StickyApp app = new StickyApp(smoke);
                    if (manage) app.ShowManage();
                    if (settings) app.ShowSettings(null);
                    Application.Run(app);
                }
                catch (Exception ex)
                {
                    Log.Write("Fatal: " + ex);
                    if (!smoke)
                    {
                        MessageBox.Show(Brand.Name + " could not start:\n\n" + ex.Message,
                            Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    return 1;
                }

                GC.KeepAlive(mutex);
            }

            if (smoke)
            {
                try { File.WriteAllText(Path.Combine(AppPaths.Root, "smoke.log"), "SMOKE OK " + DateTime.Now); }
                catch { }
            }
            return 0;
        }
    }
}
