using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Savers
{
    /// <summary>
    /// A scene drawn by the graphics card with OpenGL. Simulation runs in Simulate; Render
    /// draws a frame into a given framebuffer. If OpenGL cannot start, the scene hands
    /// everything over to a fallback scene drawn the old way.
    /// </summary>
    internal abstract class GlScene : Scene
    {
        readonly Func<Scene> makeFallback;
        Scene fallback;
        IntPtr window, dc, context;
        HiddenWindow hidden;
        bool ready, failed;
        readonly bool refuse;   // NoGl=1, for testing the fallback
        string description = "OpenGL (not started)";

        protected GlScene(SceneContext context, Func<Scene> makeFallback) : base(context.Width, context.Height, false)
        {
            this.makeFallback = makeFallback;
            refuse = context.Settings.Extra("NoGl", 0) != 0;
        }

        public override bool OwnDc { get { return true; } }

        public override string Describe() { return description; }

        /// <summary>Builds meshes, textures and shaders. The context is current.</summary>
        protected abstract void Setup();

        protected abstract void Simulate(float dt);

        /// <summary>Draws one frame into <paramref name="framebuffer"/> (0 is the window).</summary>
        protected abstract void Render(uint framebuffer, int width, int height);

        /// <summary>Frees what Setup made. The context is current.</summary>
        protected abstract void Teardown();

        public override void Attach(IntPtr handle)
        {
            window = handle;
            Start(handle);
        }

        void Start(IntPtr handle)
        {
            if (ready || failed) return;
            try
            {
                if (refuse) throw new NotSupportedException("OpenGL was turned off with NoGl=1");
                dc = Native.GetDC(handle);
                context = GL.CreateContext(dc);
                description = "OpenGL " + GL.GetString(GL.VERSION) + " on " + GL.GetString(GL.RENDERER);
                Setup();
                ready = true;
            }
            catch (Exception ex)
            {
                description = "fallback, because " + ex.Message;
                Release();
                failed = true;
                fallback = makeFallback();
                try { System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), Product.Name.Replace(" ", "") + "-opengl.txt"), ex.ToString()); }
                catch (Exception) { }
            }
        }

        bool MakeCurrent()
        {
            return ready && GL.wglMakeCurrent(dc, context);
        }

        protected override void Update(float dt)
        {
            // Off-screen (/frame) there is no window yet: start on a hidden one, so a
            // fallback, if needed, is made now and runs from the start.
            if (!ready && !failed && window == IntPtr.Zero)
            {
                hidden = new HiddenWindow();
                Start(hidden.Handle);
            }
            if (fallback != null) fallback.Step(dt);
            else Simulate(dt);
        }

        public override void Present(IntPtr target, bool everything)
        {
            if (fallback != null)
            {
                fallback.Present(target, everything);
                return;
            }
            if (!MakeCurrent()) return;
            Render(0, Width, Height);
            GL.SwapBuffers(dc);
            if (Program.Measuring) GL.Finish();
        }

        /// <summary>Renders off-screen and reads the picture back, starting OpenGL on a hidden window if need be.</summary>
        public override Bitmap Snapshot()
        {
            if (!ready && !failed && hidden == null)
            {
                hidden = new HiddenWindow();
                Start(hidden.Handle);
            }
            if (fallback != null) return fallback.Snapshot();
            MakeCurrent();
            Bitmap bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppRgb);
            using (Target target = new Target(Width, Height, GL.RGBA8, false, 0))
            {
                Render(target.Fbo, Width, Height);
                GL.BindFramebuffer(GL.FRAMEBUFFER, target.Fbo);
                GL.PixelStorei(GL.PACK_ALIGNMENT, 4);
                BitmapData data = bitmap.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                GL.ReadPixels(0, 0, Width, Height, GL.BGRA, GL.UNSIGNED_BYTE, data.Scan0);
                bitmap.UnlockBits(data);
                GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
            }
            bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY); // OpenGL rows run bottom to top
            return bitmap;
        }

        void Release()
        {
            if (context != IntPtr.Zero)
            {
                GL.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
                GL.wglDeleteContext(context);
                context = IntPtr.Zero;
            }
            if (dc != IntPtr.Zero)
            {
                Native.ReleaseDC(hidden != null ? hidden.Handle : window, dc);
                dc = IntPtr.Zero;
            }
        }

        public override void Dispose()
        {
            if (MakeCurrent())
            {
                try { Teardown(); }
                catch (Exception) { }
            }
            ready = false;
            Release();
            if (hidden != null) hidden.DestroyHandle();
            if (fallback != null) fallback.Dispose();
            base.Dispose();
        }

        /// <summary>A window that is never shown, for rendering with no screen window.</summary>
        sealed class HiddenWindow : NativeWindow
        {
            public HiddenWindow()
            {
                CreateParams cp = new CreateParams();
                cp.Caption = Product.Name;
                cp.Width = 64;
                cp.Height = 64;
                cp.Style = Native.WS_POPUP | Native.WS_CLIPCHILDREN | Native.WS_CLIPSIBLINGS;
                cp.ClassStyle = Native.CS_OWNDC;
                CreateHandle(cp);
            }
        }
    }
}
