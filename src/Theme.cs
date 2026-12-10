using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace StickiesClone
{
    public static class Theme
    {
        public static readonly Color[] Palette = new Color[]
        {
            Color.FromArgb(255, 249, 177), // yellow
            Color.FromArgb(201, 247, 197), // green
            Color.FromArgb(205, 231, 255), // blue
            Color.FromArgb(255, 214, 232), // pink
            Color.FromArgb(230, 214, 255), // purple
            Color.FromArgb(255, 224, 178), // orange
            Color.FromArgb(232, 232, 232), // grey
            Color.FromArgb(255, 255, 255)  // white
        };

        public static readonly string[] PaletteNames = new string[]
        {
            "Yellow", "Green", "Blue", "Pink", "Purple", "Orange", "Grey", "White"
        };

        public static int IndexOfColour(int argb)
        {
            for (int i = 0; i < Palette.Length; i++)
            {
                if (Palette[i].ToArgb() == argb) return i;
            }
            return 0;
        }

        public static Color Darken(Color c, double factor)
        {
            int r = (int)(c.R * factor); if (r < 0) r = 0; if (r > 255) r = 255;
            int g = (int)(c.G * factor); if (g < 0) g = 0; if (g > 255) g = 255;
            int b = (int)(c.B * factor); if (b < 0) b = 0; if (b > 255) b = 255;
            return Color.FromArgb(255, r, g, b);
        }

        public static Color TextOn(Color c)
        {
            int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
            return lum > 150 ? Color.FromArgb(25, 25, 25) : Color.White;
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        public static Icon CreateIcon(Color colour)
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Rectangle body = new Rectangle(3, 5, 26, 24);
                using (SolidBrush b = new SolidBrush(colour)) g.FillRectangle(b, body);
                using (Pen p = new Pen(Color.FromArgb(140, 0, 0, 0)))
                {
                    g.DrawRectangle(p, body);
                    g.DrawLine(p, 3, 10, 28, 10);
                }
                using (Pen p = new Pen(Color.FromArgb(110, 0, 0, 0)))
                {
                    g.DrawLine(p, 8, 16, 24, 16);
                    g.DrawLine(p, 8, 20, 24, 20);
                    g.DrawLine(p, 8, 24, 19, 24);
                }
            }
            IntPtr h = bmp.GetHicon();
            Icon tmp = Icon.FromHandle(h);
            Icon result = (Icon)tmp.Clone();
            DestroyIcon(h);
            bmp.Dispose();
            return result;
        }

        public static Bitmap ColourSwatch(Color c, int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, 1, 1, size - 3, size - 3);
                using (Pen p = new Pen(Color.FromArgb(120, 0, 0, 0))) g.DrawRectangle(p, 1, 1, size - 3, size - 3);
            }
            return bmp;
        }
    }
}
