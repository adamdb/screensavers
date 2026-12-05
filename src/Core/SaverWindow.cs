using System;
using System.Drawing;
using System.Windows.Forms;

namespace Savers
{
    internal enum WindowRole
    {
        /// <summary>Covers a monitor; any input ends the screen saver.</summary>
        FullScreen,
        /// <summary>Lives inside the little monitor in the Screen Saver Settings dialog.</summary>
        Preview,
        /// <summary>A real window that never takes focus or reacts to input (for /bench).</summary>
        Detached
    }

    internal sealed class SaverWindow : NativeWindow, IDisposable
    {
        readonly Scene scene;
        readonly WindowRole role;
        bool repaintAll = true;

        /// <summary>The window takes ownership of <paramref name="scene"/>.</summary>
        public SaverWindow(Rectangle bounds, IntPtr parent, WindowRole role, Scene scene)
        {
            this.role = role;
            this.scene = scene;

            CreateParams cp = new CreateParams();
            cp.Caption = Product.Name;
            cp.X = bounds.X;
            cp.Y = bounds.Y;
            cp.Width = bounds.Width;
            cp.Height = bounds.Height;
            if (role == WindowRole.Preview)
            {
                cp.Parent = parent;
                cp.Style = Native.WS_CHILD | Native.WS_VISIBLE;
            }
            else
            {
                cp.Style = Native.WS_POPUP | Native.WS_VISIBLE;
                cp.ExStyle = Native.WS_EX_TOOLWINDOW |
                    (role == WindowRole.FullScreen ? Native.WS_EX_TOPMOST : Native.WS_EX_NOACTIVATE);
            }
            if (scene.OwnDc)
            {
                cp.ClassStyle = Native.CS_OWNDC;
                cp.Style |= Native.WS_CLIPCHILDREN | Native.WS_CLIPSIBLINGS;
            }
            CreateHandle(cp);
            scene.Attach(Handle);
        }

        public bool Alive { get { return Handle != IntPtr.Zero; } }

        public void Frame(float dt)
        {
            scene.Step(dt);
            IntPtr window = Handle;
            if (window == IntPtr.Zero) return;
            IntPtr dc = Native.GetDC(window);
            if (dc == IntPtr.Zero) return;
            scene.Present(dc, repaintAll);
            repaintAll = false;
            Native.ReleaseDC(window, dc);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_ERASEBKGND:
                    m.Result = (IntPtr)1;
                    return;

                case Native.WM_PAINT:
                    repaintAll = true;
                    Native.ValidateRect(m.HWnd, IntPtr.Zero);
                    m.Result = IntPtr.Zero;
                    return;
            }

            if (role == WindowRole.FullScreen)
            {
                switch (m.Msg)
                {
                    case Native.WM_SETCURSOR:
                        Native.SetCursor(IntPtr.Zero);
                        m.Result = (IntPtr)1;
                        return;

                    case Native.WM_SYSCOMMAND:
                        // Already running: don't let the system start a second copy.
                        if ((m.WParam.ToInt64() & 0xFFF0) == Native.SC_SCREENSAVE)
                        {
                            m.Result = IntPtr.Zero;
                            return;
                        }
                        break;

                    case Native.WM_MOUSEMOVE:
                        if (!Program.Settling) Program.PointerAt(Cursor.Position);
                        break;

                    case Native.WM_KEYDOWN:
                    case Native.WM_SYSKEYDOWN:
                    case Native.WM_LBUTTONDOWN:
                    case Native.WM_RBUTTONDOWN:
                    case Native.WM_MBUTTONDOWN:
                    case Native.WM_XBUTTONDOWN:
                    case Native.WM_MOUSEWHEEL:
                        if (!Program.Settling) Program.Quit();
                        break;

                    case Native.WM_CLOSE:
                        Program.Quit();
                        break;

                    case Native.WM_ACTIVATEAPP:
                        if (m.WParam == IntPtr.Zero && !Program.Settling) Program.Quit();
                        break;
                }
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero) DestroyHandle();
            scene.Dispose();
        }
    }
}
