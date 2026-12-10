using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Windows.Forms;

namespace StickiesClone
{
    /// <summary>
    /// Prints notes as plain text. The text is word-wrapped to the printable
    /// width and paginated, so a long note prints on several pages instead of
    /// being cut off at the right edge or after the first page.
    /// </summary>
    public static class NotePrinter
    {
        /// <summary>The title, a blank line, then the note's text.</summary>
        public static string Compose(Note note)
        {
            if (note == null) return "";
            string title = note.DisplayTitle;
            string body = note.PlainText == null
                ? ""
                : note.PlainText.Replace("\r\n", "\n").Replace('\r', '\n');
            return title + "\n\n" + body;
        }

        /// <summary>Several selected notes, separated by a blank line.</summary>
        public static string Compose(IList<Note> notes)
        {
            if (notes == null) return "";
            List<string> parts = new List<string>();
            for (int i = 0; i < notes.Count; i++)
            {
                string text = Compose(notes[i]);
                if (text.Length > 0) parts.Add(text);
            }
            return string.Join("\n\n", parts.ToArray());
        }

        /// <summary>
        /// Splits the text into page-sized pieces for the given graphics and
        /// font. Joining the returned pieces gives back the original text, so
        /// a page break never loses characters.
        /// </summary>
        public static List<string> Paginate(Graphics g, Font font, RectangleF bounds, string text)
        {
            List<string> pages = new List<string>();
            if (text == null) text = "";
            if (text.Length == 0)
            {
                pages.Add("");
                return pages;
            }

            using (StringFormat format = new StringFormat())
            {
                // Measure with the same rules DrawString uses, and stop at a
                // whole line so a partly visible line is moved to the next page.
                format.Trimming = StringTrimming.None;
                format.FormatFlags |= StringFormatFlags.LineLimit;

                int at = 0;
                while (at < text.Length)
                {
                    int fitted;
                    int lines;
                    g.MeasureString(text.Substring(at), font,
                        new SizeF(bounds.Width, bounds.Height), format, out fitted, out lines);
                    if (fitted <= 0) fitted = 1; // always make progress
                    if (at + fitted > text.Length) fitted = text.Length - at;
                    pages.Add(text.Substring(at, fitted));
                    at += fitted;
                }
            }
            return pages;
        }

        /// <summary>
        /// Builds the document that renders the notes. The caller owns it and
        /// must dispose it; the font is freed along with the document.
        /// </summary>
        internal static PrintDocument CreateDocument(IList<Note> notes, string text)
        {
            Font font = new Font("Segoe UI", 11F);
            PrintDocument doc = new PrintDocument();
            doc.DocumentName = notes != null && notes.Count == 1
                ? notes[0].DisplayTitle
                : Brand.Name + " notes";
            doc.Disposed += delegate { font.Dispose(); };

            List<string> pages = null;
            int page = 0;
            doc.PrintPage += delegate(object s, PrintPageEventArgs e)
            {
                // Measure against the real printer's resolution, not the
                // screen, so the line breaks are correct on paper.
                if (pages == null) pages = Paginate(e.Graphics, font, e.MarginBounds, text);
                if (page >= pages.Count)
                {
                    e.HasMorePages = false;
                    return;
                }
                using (StringFormat format = new StringFormat())
                {
                    format.Trimming = StringTrimming.None;
                    format.FormatFlags |= StringFormatFlags.LineLimit;
                    e.Graphics.DrawString(pages[page], font, Brushes.Black,
                        (RectangleF)e.MarginBounds, format);
                }
                page++;
                e.HasMorePages = page < pages.Count;
            };
            return doc;
        }

        /// <summary>Shows the print dialog and prints the chosen notes.</summary>
        public static void Print(IWin32Window owner, IList<Note> notes)
        {
            string text = Compose(notes);
            if (text.Length == 0) return;

            int printerCount;
            try
            {
                printerCount = PrinterSettings.InstalledPrinters.Count;
            }
            catch (Exception ex)
            {
                Log.Write("print: printer list failed: " + ex);
                MessageBox.Show(owner,
                    "Windows printing is not available.\n\n" +
                    "Make sure the Print Spooler service is running, then try again.",
                    Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (printerCount == 0)
            {
                Log.Write("print: no printer is installed");
                MessageBox.Show(owner,
                    "No printer is installed.\n\nInstall a printer, then try again.",
                    Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (PrintDocument doc = CreateDocument(notes, text))
            {
                try
                {
                    using (PrintDialog d = new PrintDialog())
                    {
                        d.Document = doc;
                        d.UseEXDialog = true;
                        if (d.ShowDialog(owner) == DialogResult.OK)
                        {
                            doc.Print();
                            Log.Write("Printed: " + doc.DocumentName + " via " +
                                doc.PrinterSettings.PrinterName);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Write("print: " + ex);
                    MessageBox.Show(owner,
                        "The note could not be printed.\n\n" + ex.Message,
                        Brand.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        /// <summary>
        /// Prints to a file instead of the spooler. Used by --printtest to
        /// exercise the real print path against a printer driver.
        /// </summary>
        internal static bool PrintToFile(IList<Note> notes, string printer, string path)
        {
            string text = Compose(notes);
            if (text.Length == 0) return false;

            using (PrintDocument doc = CreateDocument(notes, text))
            {
                doc.PrinterSettings.PrinterName = printer;
                doc.PrinterSettings.PrintToFile = true;
                doc.PrinterSettings.PrintFileName = path;
                doc.Print();
            }
            FileInfo info = new FileInfo(path);
            return info.Exists && info.Length > 0;
        }
    }
}
