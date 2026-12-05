using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Savers
{
    /// <summary>Stand-ins used only by the developer switches.</summary>
    internal static class DevArt
    {
        /// <summary>A made-up desktop (wallpaper, a few windows, a taskbar), so tests never need the real one.</summary>
        public static Surface FakeDesktop(int width, int height)
        {
            Surface surface = new Surface(width, height);
            using (Bitmap bitmap = surface.Wrap(PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (LinearGradientBrush wallpaper = new LinearGradientBrush(new Point(0, 0), new Point(width, height), Paint.Rgb(0x1E4FA0), Paint.Rgb(0x8A3FA8)))
                    g.FillRectangle(wallpaper, 0, 0, width, height);
                float k = height / 1080f;
                DrawWindow(g, 120 * k, 90 * k, 760 * k, 520 * k, 0x2B5797, k);
                DrawWindow(g, 640 * k, 260 * k, 820 * k, 560 * k, 0x3A7D44, k);
                DrawWindow(g, width - 640 * k, 140 * k, 520 * k, 380 * k, 0xA8432B, k);
                using (SolidBrush bar = new SolidBrush(Paint.Rgb(0x1C2230)))
                    g.FillRectangle(bar, 0, height - 48 * k, width, 48 * k);
                using (SolidBrush icon = new SolidBrush(Paint.Rgb(0x5B8DEF)))
                    for (int i = 0; i < 6; i++)
                        g.FillRectangle(icon, width / 2f - 150 * k + i * 52 * k, height - 38 * k, 30 * k, 30 * k);
            }
            surface.MakeOpaque();
            return surface;
        }

        static void DrawWindow(Graphics g, float x, float y, float w, float h, int accent, float k)
        {
            using (SolidBrush body = new SolidBrush(Paint.Rgb(0xF7F8FA)))
            using (SolidBrush title = new SolidBrush(Paint.Rgb(accent)))
            using (SolidBrush text = new SolidBrush(Paint.Rgb(0xB9C0CC)))
            using (Pen edge = new Pen(Paint.Rgb(0x6A7384), 1.5f * k))
            {
                g.FillRectangle(body, x, y, w, h);
                g.FillRectangle(title, x, y, w, 34 * k);
                for (float line = y + 60 * k; line < y + h - 30 * k; line += 28 * k)
                    g.FillRectangle(text, x + 24 * k, line, (w - 48 * k) * (0.55f + 0.4f * (float)Math.Abs(Math.Sin(line))), 10 * k);
                g.DrawRectangle(edge, x, y, w, h);
            }
        }
    }
}
