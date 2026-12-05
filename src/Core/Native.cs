using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Savers
{
    internal static class Native
    {
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_CHILD = 0x40000000;
        public const int WS_VISIBLE = 0x10000000;
        public const int WS_CLIPCHILDREN = 0x02000000;
        public const int WS_CLIPSIBLINGS = 0x04000000;
        public const int CS_OWNDC = 0x0020;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int WM_CLOSE = 0x0010;
        public const int WM_PAINT = 0x000F;
        public const int WM_ERASEBKGND = 0x0014;
        public const int WM_ACTIVATEAPP = 0x001C;
        public const int WM_SETCURSOR = 0x0020;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSCOMMAND = 0x0112;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_XBUTTONDOWN = 0x020B;
        public const int SC_SCREENSAVE = 0xF140;

        public const uint SRCCOPY = 0x00CC0020;
        public const uint BLACKNESS = 0x00000042;
        public const uint CAPTUREBLT = 0x40000000;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat;
        }

        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ValidateRect(IntPtr hWnd, IntPtr rect);
        [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr cursor);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hWnd);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr value);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();

        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] public static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
        [DllImport("gdi32.dll")] public static extern bool PatBlt(IntPtr dst, int x, int y, int w, int h, uint rop);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();
        [DllImport("msimg32.dll")] public static extern bool AlphaBlend(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, BLENDFUNCTION blend);

        /// <summary>
        /// Per-monitor awareness makes every screen report its true pixel size, so sprites
        /// are rendered sharp instead of being stretched by the compositor.
        /// </summary>
        public static void SetDpiAwareness(bool perMonitor)
        {
            if (perMonitor)
            {
                try
                {
                    if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; // PER_MONITOR_AWARE_V2
                }
                catch (EntryPointNotFoundException) { }
            }
            try { SetProcessDPIAware(); }
            catch (EntryPointNotFoundException) { }
        }

        /// <summary>
        /// A child window has to live in the same DPI world as the window that hosts it, so
        /// the preview adopts whatever the Screen Saver Settings dialog is using.
        /// </summary>
        public static void MatchDpiAwareness(IntPtr host)
        {
            try
            {
                IntPtr context = GetWindowDpiAwarenessContext(host);
                if (context != IntPtr.Zero && SetThreadDpiAwarenessContext(context) != IntPtr.Zero) return;
            }
            catch (EntryPointNotFoundException) { }
            SetDpiAwareness(false);
        }

        /// <summary>What is on screen inside <paramref name="bounds"/> (virtual-screen pixels), as an opaque surface.</summary>
        public static Surface CaptureScreen(Rectangle bounds)
        {
            Surface surface = new Surface(bounds.Width, bounds.Height);
            IntPtr screen = GetDC(IntPtr.Zero);
            try
            {
                BitBlt(surface.Dc, 0, 0, bounds.Width, bounds.Height, screen, bounds.X, bounds.Y, SRCCOPY | CAPTUREBLT);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screen);
            }
            surface.MakeOpaque();
            return surface;
        }
    }

    /// <summary>A 32-bit top-down DIB selected into its own memory DC.</summary>
    internal sealed unsafe class Surface : IDisposable
    {
        public readonly int Width, Height;
        public readonly IntPtr Dc;
        public readonly IntPtr Bits;
        IntPtr bitmap, previous;

        public Surface(int width, int height)
        {
            Width = Math.Max(1, width);
            Height = Math.Max(1, height);
            Native.BITMAPINFOHEADER header = new Native.BITMAPINFOHEADER();
            header.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            header.biWidth = Width;
            header.biHeight = -Height;
            header.biPlanes = 1;
            header.biBitCount = 32;
            Dc = Native.CreateCompatibleDC(IntPtr.Zero);
            bitmap = Native.CreateDIBSection(Dc, ref header, 0, out Bits, IntPtr.Zero, 0);
            if (Dc == IntPtr.Zero || bitmap == IntPtr.Zero || Bits == IntPtr.Zero)
                throw new InvalidOperationException("Could not allocate a " + Width + "x" + Height + " drawing surface.");
            previous = Native.SelectObject(Dc, bitmap);
        }

        public Rectangle Bounds { get { return new Rectangle(0, 0, Width, Height); } }

        /// <summary>A GDI+ view over the same pixels. Dispose it before the surface.</summary>
        public Bitmap Wrap(PixelFormat format)
        {
            return new Bitmap(Width, Height, Width * 4, format, Bits);
        }

        /// <summary>Copies the same rectangle of this surface onto <paramref name="target"/>.</summary>
        public void CopyTo(Surface target, Rectangle r)
        {
            Native.BitBlt(target.Dc, r.X, r.Y, r.Width, r.Height, Dc, r.X, r.Y, Native.SRCCOPY);
        }

        /// <summary>Scales the (premultiplied) colour channels, leaving coverage alone.</summary>
        public void Tint(float red, float green, float blue)
        {
            Native.GdiFlush();
            byte* p = (byte*)Bits;
            long n = (long)Width * Height * 4;
            for (long i = 0; i < n; i += 4)
            {
                p[i] = (byte)(p[i] * blue);
                p[i + 1] = (byte)(p[i + 1] * green);
                p[i + 2] = (byte)(p[i + 2] * red);
            }
        }

        /// <summary>Mixes every (premultiplied) pixel toward <paramref name="rgb"/>, as if seen through haze.</summary>
        public void Fog(int rgb, float amount)
        {
            Native.GdiFlush();
            int fr = (rgb >> 16) & 255, fg = (rgb >> 8) & 255, fb = rgb & 255;
            int keep = (int)((1 - amount) * 256), mix = (int)(amount * 256);
            byte* p = (byte*)Bits;
            long n = (long)Width * Height * 4;
            for (long i = 0; i < n; i += 4)
            {
                int a = p[i + 3];
                if (a == 0) continue;
                p[i] = (byte)((p[i] * keep + fb * a / 255 * mix) >> 8);
                p[i + 1] = (byte)((p[i + 1] * keep + fg * a / 255 * mix) >> 8);
                p[i + 2] = (byte)((p[i + 2] * keep + fr * a / 255 * mix) >> 8);
            }
        }

        public void MakeOpaque()
        {
            Native.GdiFlush();
            uint* p = (uint*)Bits;
            long n = (long)Width * Height;
            for (long i = 0; i < n; i++) p[i] |= 0xFF000000u;
        }

        /// <summary>Fills a rectangle (clipped to the surface) with an opaque colour.</summary>
        public void Fill(Rectangle r, int rgb)
        {
            r.Intersect(Bounds);
            if (r.Width <= 0 || r.Height <= 0) return;
            Native.GdiFlush();
            uint colour = 0xFF000000u | (uint)(rgb & 0xFFFFFF);
            uint* row = (uint*)Bits + (long)r.Y * Width + r.X;
            for (int y = 0; y < r.Height; y++, row += Width)
                for (int x = 0; x < r.Width; x++) row[x] = colour;
        }

        /// <summary>The colour at a point, clamped to the surface, as 0xRRGGBB.</summary>
        public int Pixel(int x, int y)
        {
            x = Math.Max(0, Math.Min(Width - 1, x));
            y = Math.Max(0, Math.Min(Height - 1, y));
            Native.GdiFlush();
            return (int)(((uint*)Bits)[(long)y * Width + x] & 0xFFFFFFu);
        }

        public void Dispose()
        {
            if (bitmap == IntPtr.Zero) return;
            Native.SelectObject(Dc, previous);
            Native.DeleteObject(bitmap);
            Native.DeleteDC(Dc);
            bitmap = IntPtr.Zero;
        }
    }
}
