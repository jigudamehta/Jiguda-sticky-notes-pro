using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.IO;
using System.Text;

namespace StickiesClone
{
    /// <summary>
    /// Test-only entry point: prints a long sample note to a PDF file through
    /// a real printer driver, so the whole print path (pagination, GDI+ text
    /// drawing, driver) is exercised without showing the print dialog.
    /// <c>JigudasStickies.exe --printtest [output.pdf]</c>
    /// </summary>
    public static class PrintTest
    {
        public static int Run(string path)
        {
            if (string.IsNullOrEmpty(path)) path = Path.Combine(AppPaths.Root, "printtest.pdf");

            string printer = null;
            try
            {
                foreach (string name in PrinterSettings.InstalledPrinters)
                {
                    if (name.IndexOf("Print to PDF", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        printer = name;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("PRINT SKIP printer list: " + ex.Message);
                return 0;
            }

            if (printer == null)
            {
                Console.WriteLine("PRINT SKIP no PDF printer installed");
                return 0;
            }

            try
            {
                Note note = new Note();
                note.CustomTitle = "Print test";
                StringBuilder body = new StringBuilder();
                for (int i = 1; i <= 120; i++)
                    body.Append("Line ").Append(i).Append(": the quick brown fox jumps over the lazy dog. ")
                        .Append(new string('x', 40)).Append("\r\n");
                note.PlainText = body.ToString();

                if (File.Exists(path)) File.Delete(path);
                List<Note> notes = new List<Note>();
                notes.Add(note);
                bool ok = NotePrinter.PrintToFile(notes, printer, path);
                long size = File.Exists(path) ? new FileInfo(path).Length : 0;
                Console.WriteLine(ok
                    ? "PRINT OK " + size + " bytes via " + printer + " -> " + path
                    : "PRINT FAILED " + size + " bytes via " + printer + " -> " + path);
                return ok ? 0 : 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("PRINT ERROR " + ex);
                return 1;
            }
        }
    }
}
