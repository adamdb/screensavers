using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Savers
{
    /// <summary>
    /// OpenGL 3.3 core, bound by hand: the old 1.1 entry points come straight from
    /// opengl32.dll, everything newer through wglGetProcAddress once a context exists.
    /// A delegate field named Foo binds glFoo; a suffix after an underscore marks another
    /// signature for the same function.
    /// </summary>
    internal static class GL
    {
        const string Lib = "opengl32.dll";

        public const uint DEPTH_BUFFER_BIT = 0x0100, COLOR_BUFFER_BIT = 0x4000;
        public const uint POINTS = 0, LINES = 1, TRIANGLES = 4, TRIANGLE_STRIP = 5;
        public const uint DEPTH_TEST = 0x0B71, BLEND = 0x0BE2, CULL_FACE = 0x0B44, MULTISAMPLE = 0x809D;
        public const uint SAMPLE_ALPHA_TO_COVERAGE = 0x809E, POLYGON_OFFSET_FILL = 0x8037, DEPTH_CLAMP = 0x864F;
        public const uint FRONT = 0x0404, BACK = 0x0405;
        public const uint LESS = 0x0201, LEQUAL = 0x0203;
        public const uint ZERO = 0, ONE = 1, SRC_ALPHA = 0x0302, ONE_MINUS_SRC_ALPHA = 0x0303;
        public const uint UNSIGNED_BYTE = 0x1401, UNSIGNED_INT = 0x1405, FLOAT = 0x1406, HALF_FLOAT = 0x140B;
        public const uint TEXTURE_2D = 0x0DE1, TEXTURE0 = 0x84C0;
        public const uint TEXTURE_MAG_FILTER = 0x2800, TEXTURE_MIN_FILTER = 0x2801, TEXTURE_WRAP_S = 0x2802, TEXTURE_WRAP_T = 0x2803;
        public const uint TEXTURE_BORDER_COLOR = 0x1004, TEXTURE_MAX_ANISOTROPY = 0x84FE;
        public const uint NEAREST = 0x2600, LINEAR = 0x2601, LINEAR_MIPMAP_LINEAR = 0x2703;
        public const uint REPEAT = 0x2901, CLAMP_TO_EDGE = 0x812F, CLAMP_TO_BORDER = 0x812D;
        public const uint TEXTURE_COMPARE_MODE = 0x884C, TEXTURE_COMPARE_FUNC = 0x884D, COMPARE_REF_TO_TEXTURE = 0x884E;
        public const uint RED = 0x1903, RGB = 0x1907, RGBA = 0x1908, BGRA = 0x80E1, DEPTH_COMPONENT = 0x1902;
        public const uint RGBA8 = 0x8058, SRGB8_ALPHA8 = 0x8C43, RGBA16F = 0x881A, R11F_G11F_B10F = 0x8C3A, R8 = 0x8229;
        public const uint DEPTH_COMPONENT24 = 0x81A6, DEPTH_COMPONENT32F = 0x8CAC;
        public const uint ARRAY_BUFFER = 0x8892, ELEMENT_ARRAY_BUFFER = 0x8893, STATIC_DRAW = 0x88E4, DYNAMIC_DRAW = 0x88E8;
        public const uint FRAGMENT_SHADER = 0x8B30, VERTEX_SHADER = 0x8B31, COMPILE_STATUS = 0x8B81, LINK_STATUS = 0x8B82;
        public const uint FRAMEBUFFER = 0x8D40, READ_FRAMEBUFFER = 0x8CA8, DRAW_FRAMEBUFFER = 0x8CA9, RENDERBUFFER = 0x8D41;
        public const uint COLOR_ATTACHMENT0 = 0x8CE0, DEPTH_ATTACHMENT = 0x8D00, FRAMEBUFFER_COMPLETE = 0x8CD5;
        public const uint VENDOR = 0x1F00, RENDERER = 0x1F01, VERSION = 0x1F02;
        public const uint PACK_ALIGNMENT = 0x0D05, UNPACK_ALIGNMENT = 0x0CF5, MAX_SAMPLES = 0x8D57;

        // ------------------------------------------------------- exported 1.1 calls
        [DllImport(Lib, EntryPoint = "glClear")] public static extern void Clear(uint mask);
        [DllImport(Lib, EntryPoint = "glClearColor")] public static extern void ClearColor(float r, float g, float b, float a);
        [DllImport(Lib, EntryPoint = "glViewport")] public static extern void Viewport(int x, int y, int w, int h);
        [DllImport(Lib, EntryPoint = "glEnable")] public static extern void Enable(uint cap);
        [DllImport(Lib, EntryPoint = "glDisable")] public static extern void Disable(uint cap);
        [DllImport(Lib, EntryPoint = "glBlendFunc")] public static extern void BlendFunc(uint source, uint destination);
        [DllImport(Lib, EntryPoint = "glDepthMask")] public static extern void DepthMask(byte flag);
        [DllImport(Lib, EntryPoint = "glDepthFunc")] public static extern void DepthFunc(uint func);
        [DllImport(Lib, EntryPoint = "glCullFace")] public static extern void CullFace(uint mode);
        [DllImport(Lib, EntryPoint = "glPolygonOffset")] public static extern void PolygonOffset(float factor, float units);
        [DllImport(Lib, EntryPoint = "glColorMask")] public static extern void ColorMask(byte r, byte g, byte b, byte a);
        [DllImport(Lib, EntryPoint = "glDrawArrays")] public static extern void DrawArrays(uint mode, int first, int count);
        [DllImport(Lib, EntryPoint = "glDrawElements")] public static extern void DrawElements(uint mode, int count, uint type, IntPtr offset);
        [DllImport(Lib, EntryPoint = "glGenTextures")] public static extern void GenTextures(int n, out uint texture);
        [DllImport(Lib, EntryPoint = "glDeleteTextures")] public static extern void DeleteTextures(int n, ref uint texture);
        [DllImport(Lib, EntryPoint = "glBindTexture")] public static extern void BindTexture(uint target, uint texture);
        [DllImport(Lib, EntryPoint = "glTexImage2D")] public static extern void TexImage2D(uint target, int level, int internalFormat, int w, int h, int border, uint format, uint type, IntPtr pixels);
        [DllImport(Lib, EntryPoint = "glTexImage2D")] public static extern void TexImage2D(uint target, int level, int internalFormat, int w, int h, int border, uint format, uint type, byte[] pixels);
        [DllImport(Lib, EntryPoint = "glTexParameteri")] public static extern void TexParameteri(uint target, uint name, int value);
        [DllImport(Lib, EntryPoint = "glTexParameterf")] public static extern void TexParameterf(uint target, uint name, float value);
        [DllImport(Lib, EntryPoint = "glTexParameterfv")] public static extern void TexParameterfv(uint target, uint name, float[] value);
        [DllImport(Lib, EntryPoint = "glReadPixels")] public static extern void ReadPixels(int x, int y, int w, int h, uint format, uint type, IntPtr data);
        [DllImport(Lib, EntryPoint = "glPixelStorei")] public static extern void PixelStorei(uint name, int value);
        [DllImport(Lib, EntryPoint = "glGetIntegerv")] public static extern void GetIntegerv(uint name, out int value);
        [DllImport(Lib, EntryPoint = "glGetError")] public static extern uint GetError();
        [DllImport(Lib, EntryPoint = "glFinish")] public static extern void Finish();
        [DllImport(Lib, EntryPoint = "glGetString")] static extern IntPtr GetStringPointer(uint name);

        public static string GetString(uint name)
        {
            IntPtr text = GetStringPointer(name);
            return text == IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(text);
        }

        // ------------------------------------------------------------- contexts
        [DllImport(Lib)] public static extern IntPtr wglCreateContext(IntPtr dc);
        [DllImport(Lib)] public static extern bool wglMakeCurrent(IntPtr dc, IntPtr context);
        [DllImport(Lib)] public static extern bool wglDeleteContext(IntPtr context);
        [DllImport(Lib, CharSet = CharSet.Ansi, BestFitMapping = false)] static extern IntPtr wglGetProcAddress(string name);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string name);

        [StructLayout(LayoutKind.Sequential)]
        public struct PIXELFORMATDESCRIPTOR
        {
            public short nSize, nVersion;
            public int dwFlags;
            public byte iPixelType, cColorBits, cRedBits, cRedShift, cGreenBits, cGreenShift, cBlueBits, cBlueShift;
            public byte cAlphaBits, cAlphaShift, cAccumBits, cAccumRedBits, cAccumGreenBits, cAccumBlueBits, cAccumAlphaBits;
            public byte cDepthBits, cStencilBits, cAuxBuffers, iLayerType, bReserved;
            public int dwLayerMask, dwVisibleMask, dwDamageMask;
        }
        [DllImport("gdi32.dll")] static extern int ChoosePixelFormat(IntPtr dc, ref PIXELFORMATDESCRIPTOR pfd);
        [DllImport("gdi32.dll")] static extern bool SetPixelFormat(IntPtr dc, int format, ref PIXELFORMATDESCRIPTOR pfd);
        [DllImport("gdi32.dll")] static extern int GetPixelFormat(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool SwapBuffers(IntPtr dc);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate IntPtr CreateContextAttribsFn(IntPtr dc, IntPtr share, int[] attributes);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate bool SwapIntervalFn(int interval);

        static bool loaded;

        /// <summary>
        /// Makes an OpenGL 3.3 core context for a window's device context and makes it
        /// current. Throws if the graphics driver cannot.
        /// </summary>
        public static IntPtr CreateContext(IntPtr dc)
        {
            LoadLibrary(Lib); // must be loaded before the pixel format calls reach the driver
            PIXELFORMATDESCRIPTOR pfd = new PIXELFORMATDESCRIPTOR();
            pfd.nSize = (short)Marshal.SizeOf(typeof(PIXELFORMATDESCRIPTOR));
            pfd.nVersion = 1;
            pfd.dwFlags = 0x04 | 0x20 | 0x01 | 0x8000; // draw to window, OpenGL, double buffer, composition
            pfd.cColorBits = 32;
            pfd.cAlphaBits = 8;
            if (GetPixelFormat(dc) == 0)
            {
                int format = ChoosePixelFormat(dc, ref pfd);
                if (format == 0 || !SetPixelFormat(dc, format, ref pfd)) throw new NotSupportedException("No OpenGL pixel format");
            }

            IntPtr legacy = wglCreateContext(dc);
            if (legacy == IntPtr.Zero || !wglMakeCurrent(dc, legacy)) throw new NotSupportedException("No OpenGL context");
            IntPtr context = IntPtr.Zero;
            try
            {
                IntPtr create = Proc("wglCreateContextAttribsARB");
                if (create == IntPtr.Zero) throw new NotSupportedException("OpenGL 3.3 is not available");
                CreateContextAttribsFn createContext = (CreateContextAttribsFn)Marshal.GetDelegateForFunctionPointer(create, typeof(CreateContextAttribsFn));
                int[] attributes = { 0x2091, 3, 0x2092, 3, 0x9126, 1, 0 }; // 3.3, core profile
                context = createContext(dc, IntPtr.Zero, attributes);
            }
            finally
            {
                wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
                wglDeleteContext(legacy);
            }
            if (context == IntPtr.Zero || !wglMakeCurrent(dc, context))
            {
                if (context != IntPtr.Zero) wglDeleteContext(context);
                throw new NotSupportedException("OpenGL 3.3 is not available");
            }
            if (!loaded)
            {
                Load();
                loaded = true;
            }
            // The frame loop paces itself on the compositor, so don't wait in SwapBuffers too.
            IntPtr interval = Proc("wglSwapIntervalEXT");
            if (interval != IntPtr.Zero) ((SwapIntervalFn)Marshal.GetDelegateForFunctionPointer(interval, typeof(SwapIntervalFn)))(0);
            return context;
        }

        static IntPtr Proc(string name)
        {
            IntPtr p = wglGetProcAddress(name);
            long v = p.ToInt64();
            return v >= -1 && v <= 3 ? IntPtr.Zero : p;
        }

        static void Load()
        {
            foreach (FieldInfo field in typeof(GL).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!typeof(Delegate).IsAssignableFrom(field.FieldType)) continue;
                string name = field.Name;
                int cut = name.IndexOf('_');
                if (cut > 0) name = name.Substring(0, cut);
                IntPtr p = Proc("gl" + name);
                if (p == IntPtr.Zero) throw new NotSupportedException("OpenGL function gl" + name + " is missing");
                field.SetValue(null, Marshal.GetDelegateForFunctionPointer(p, field.FieldType));
            }
        }

        // ----------------------------------------------------- newer entry points
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate uint U_U(uint a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate uint U_();
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_U(uint a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_UU(uint a, uint b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_UUUU(uint a, uint b, uint c, uint d);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_UUoI(uint a, uint b, out int c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void InfoLogFn(uint a, int max, out int length, StringBuilder log);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void ShaderSourceFn(uint shader, int count, string[] source, IntPtr lengths);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate int I_US(uint program, string name);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_UUS(uint program, uint index, string name);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_II(int a, int b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_IF(int a, float b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_IFF(int a, float b, float c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_IFFF(int a, float b, float c, float d);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_IFFFF(int a, float b, float c, float d, float e);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void V_IIFa(int location, int count, float[] values);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void MatrixFn(int location, int count, byte transpose, float[] values);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void GenFn(int n, out uint id);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void DeleteFn(int n, ref uint id);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void BufferFloatsFn(uint target, IntPtr size, float[] data, uint usage);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void BufferIntsFn(uint target, IntPtr size, uint[] data, uint usage);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void BufferSubFloatsFn(uint target, IntPtr offset, IntPtr size, float[] data);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void AttribPointerFn(uint index, int size, uint type, byte normalized, int stride, IntPtr offset);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void DrawElementsInstancedFn(uint mode, int count, uint type, IntPtr offset, int instances);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void DrawArraysInstancedFn(uint mode, int first, int count, int instances);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void FramebufferTextureFn(uint target, uint attachment, uint textureTarget, uint texture, int level);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void StorageMultisampleFn(uint target, int samples, uint format, int w, int h);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void BlitFn(int sx0, int sy0, int sx1, int sy1, int dx0, int dy0, int dx1, int dy1, uint mask, uint filter);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] public delegate void DrawBuffersFn(int n, uint[] buffers);

        // Filled in by Load, through reflection.
#pragma warning disable 649
        public static U_U CreateShader;
        public static U_ CreateProgram;
        public static ShaderSourceFn ShaderSource;
        public static V_U CompileShader, LinkProgram, UseProgram, DeleteShader, DeleteProgram, BindVertexArray;
        public static V_U GenerateMipmap, ActiveTexture, EnableVertexAttribArray;
        public static V_UU AttachShader, BindBuffer, BindFramebuffer, BindRenderbuffer, VertexAttribDivisor;
        public static V_UUUU BlendFuncSeparate;
        public static V_UUoI GetShaderiv, GetProgramiv;
        public static InfoLogFn GetShaderInfoLog, GetProgramInfoLog;
        public static I_US GetUniformLocation;
        public static V_UUS BindAttribLocation;
        public static V_II Uniform1i;
        public static V_IF Uniform1f;
        public static V_IFF Uniform2f;
        public static V_IFFF Uniform3f;
        public static V_IFFFF Uniform4f;
        public static V_IIFa Uniform3fv, Uniform4fv;
        public static MatrixFn UniformMatrix4fv;
        public static GenFn GenBuffers, GenVertexArrays, GenFramebuffers, GenRenderbuffers;
        public static DeleteFn DeleteBuffers, DeleteVertexArrays, DeleteFramebuffers, DeleteRenderbuffers;
        public static BufferFloatsFn BufferData_Floats;
        public static BufferIntsFn BufferData_Ints;
        public static BufferSubFloatsFn BufferSubData;
        public static AttribPointerFn VertexAttribPointer;
        public static DrawElementsInstancedFn DrawElementsInstanced;
        public static DrawArraysInstancedFn DrawArraysInstanced;
        public static FramebufferTextureFn FramebufferTexture2D;
        public static V_UUUU FramebufferRenderbuffer;
        public static StorageMultisampleFn RenderbufferStorageMultisample;
        public static U_U CheckFramebufferStatus;
        public static BlitFn BlitFramebuffer;
        public static DrawBuffersFn DrawBuffers;
#pragma warning restore 649

        // -------------------------------------------------------------- helpers

        /// <summary>Compiles and links a program; attribute names are bound to locations in order.</summary>
        public static uint Program(string name, string vertex, string fragment, params string[] attributes)
        {
            uint vs = Shader(name, VERTEX_SHADER, vertex), fs = Shader(name, FRAGMENT_SHADER, fragment);
            uint program = CreateProgram();
            AttachShader(program, vs);
            AttachShader(program, fs);
            for (int i = 0; i < attributes.Length; i++) BindAttribLocation(program, (uint)i, attributes[i]);
            LinkProgram(program);
            int ok;
            GetProgramiv(program, LINK_STATUS, out ok);
            DeleteShader(vs);
            DeleteShader(fs);
            if (ok == 0)
            {
                StringBuilder log = new StringBuilder(8192);
                int length;
                GetProgramInfoLog(program, log.Capacity, out length, log);
                throw new InvalidOperationException("Linking " + name + ": " + log);
            }
            return program;
        }

        static uint Shader(string name, uint type, string source)
        {
            uint shader = CreateShader(type);
            ShaderSource(shader, 1, new[] { source }, IntPtr.Zero);
            CompileShader(shader);
            int ok;
            GetShaderiv(shader, COMPILE_STATUS, out ok);
            if (ok == 0)
            {
                StringBuilder log = new StringBuilder(8192);
                int length;
                GetShaderInfoLog(shader, log.Capacity, out length, log);
                throw new InvalidOperationException("Compiling " + name + (type == VERTEX_SHADER ? " (vertex): " : " (fragment): ") + log);
            }
            return shader;
        }

        public static uint Texture(int width, int height, uint internalFormat, uint format, uint type, byte[] pixels, uint filter, uint wrap)
        {
            uint texture;
            GenTextures(1, out texture);
            BindTexture(TEXTURE_2D, texture);
            PixelStorei(UNPACK_ALIGNMENT, 1);
            if (pixels != null) TexImage2D(TEXTURE_2D, 0, (int)internalFormat, width, height, 0, format, type, pixels);
            else TexImage2D(TEXTURE_2D, 0, (int)internalFormat, width, height, 0, format, type, IntPtr.Zero);
            TexParameteri(TEXTURE_2D, TEXTURE_MIN_FILTER, (int)filter);
            TexParameteri(TEXTURE_2D, TEXTURE_MAG_FILTER, (int)(filter == NEAREST ? NEAREST : LINEAR));
            TexParameteri(TEXTURE_2D, TEXTURE_WRAP_S, (int)wrap);
            TexParameteri(TEXTURE_2D, TEXTURE_WRAP_T, (int)wrap);
            if (filter == LINEAR_MIPMAP_LINEAR) GenerateMipmap(TEXTURE_2D);
            return texture;
        }

        public static void Bind(int unit, uint texture)
        {
            ActiveTexture(TEXTURE0 + (uint)unit);
            BindTexture(TEXTURE_2D, texture);
        }
    }

    /// <summary>Uniform locations of one program, looked up by name once.</summary>
    internal sealed class Shader
    {
        public readonly uint Id;
        readonly Dictionary<string, int> locations = new Dictionary<string, int>();

        public Shader(string name, string vertex, string fragment, params string[] attributes)
        {
            Id = GL.Program(name, vertex, fragment, attributes);
        }

        public void Use() { GL.UseProgram(Id); }

        int At(string name)
        {
            int location;
            if (!locations.TryGetValue(name, out location))
            {
                location = GL.GetUniformLocation(Id, name);
                locations[name] = location;
            }
            return location;
        }

        public void Set(string name, int value) { int l = At(name); if (l >= 0) GL.Uniform1i(l, value); }
        public void Set(string name, float value) { int l = At(name); if (l >= 0) GL.Uniform1f(l, value); }
        public void Set(string name, float x, float y) { int l = At(name); if (l >= 0) GL.Uniform2f(l, x, y); }
        public void Set(string name, Vec3 v) { int l = At(name); if (l >= 0) GL.Uniform3f(l, v.X, v.Y, v.Z); }
        public void Set(string name, float x, float y, float z, float w) { int l = At(name); if (l >= 0) GL.Uniform4f(l, x, y, z, w); }
        public void Set(string name, Mat4 m) { int l = At(name); if (l >= 0) GL.UniformMatrix4fv(l, 1, 0, m.M); }
        public void Set4(string name, float[] values) { int l = At(name); if (l >= 0) GL.Uniform4fv(l, values.Length / 4, values); }
    }

    /// <summary>Interleaved float vertices (and optional indices) in a vertex array.</summary>
    internal sealed class Mesh : IDisposable
    {
        uint vao, vbo, ibo, instances;
        readonly int count;
        readonly bool indexed;
        int attributeCount;

        /// <summary><paramref name="layout"/> lists the float count of each attribute, in location order.</summary>
        public Mesh(float[] vertices, int[] layout, uint[] indices)
        {
            GL.GenVertexArrays(1, out vao);
            GL.BindVertexArray(vao);
            GL.GenBuffers(1, out vbo);
            GL.BindBuffer(GL.ARRAY_BUFFER, vbo);
            GL.BufferData_Floats(GL.ARRAY_BUFFER, new IntPtr(vertices.Length * 4), vertices, GL.STATIC_DRAW);
            int stride = 0;
            foreach (int size in layout) stride += size;
            Attributes(layout, stride, 0, 0);
            if (indices != null)
            {
                GL.GenBuffers(1, out ibo);
                GL.BindBuffer(GL.ELEMENT_ARRAY_BUFFER, ibo);
                GL.BufferData_Ints(GL.ELEMENT_ARRAY_BUFFER, new IntPtr(indices.Length * 4), indices, GL.STATIC_DRAW);
                count = indices.Length;
                indexed = true;
            }
            else
            {
                count = vertices.Length / stride;
            }
            attributeCount = layout.Length;
            GL.BindVertexArray(0);
        }

        void Attributes(int[] layout, int stride, int first, uint divisor)
        {
            int offset = 0;
            for (int i = 0; i < layout.Length; i++)
            {
                uint index = (uint)(first + i);
                GL.EnableVertexAttribArray(index);
                GL.VertexAttribPointer(index, layout[i], GL.FLOAT, 0, stride * 4, new IntPtr(offset * 4));
                if (divisor > 0) GL.VertexAttribDivisor(index, divisor);
                offset += layout[i];
            }
        }

        /// <summary>Per-instance attributes, placed after the vertex attributes.</summary>
        public void SetInstances(float[] data, int[] layout)
        {
            GL.BindVertexArray(vao);
            if (instances == 0)
            {
                GL.GenBuffers(1, out instances);
                GL.BindBuffer(GL.ARRAY_BUFFER, instances);
                int stride = 0;
                foreach (int size in layout) stride += size;
                Attributes(layout, stride, attributeCount, 1);
            }
            GL.BindBuffer(GL.ARRAY_BUFFER, instances);
            GL.BufferData_Floats(GL.ARRAY_BUFFER, new IntPtr(data.Length * 4), data, GL.DYNAMIC_DRAW);
            GL.BindVertexArray(0);
        }

        public void Draw()
        {
            GL.BindVertexArray(vao);
            if (indexed) GL.DrawElements(GL.TRIANGLES, count, GL.UNSIGNED_INT, IntPtr.Zero);
            else GL.DrawArrays(GL.TRIANGLES, 0, count);
        }

        public void Draw(int instanceCount)
        {
            if (instanceCount <= 0) return;
            GL.BindVertexArray(vao);
            if (indexed) GL.DrawElementsInstanced(GL.TRIANGLES, count, GL.UNSIGNED_INT, IntPtr.Zero, instanceCount);
            else GL.DrawArraysInstanced(GL.TRIANGLES, 0, count, instanceCount);
        }

        public void Dispose()
        {
            if (vao != 0) GL.DeleteVertexArrays(1, ref vao);
            if (vbo != 0) GL.DeleteBuffers(1, ref vbo);
            if (ibo != 0) GL.DeleteBuffers(1, ref ibo);
            if (instances != 0) GL.DeleteBuffers(1, ref instances);
            vao = vbo = ibo = instances = 0;
        }
    }

    /// <summary>A framebuffer: colour as a texture (or multisampled storage) and an optional depth buffer.</summary>
    internal sealed class Target : IDisposable
    {
        public uint Fbo, Color, Depth, ColorBuffer, DepthBuffer;
        public readonly int Width, Height, Samples;

        /// <summary>
        /// colourFormat 0 means no colour. With samples &gt; 1 both are multisampled
        /// renderbuffers; otherwise colour and depth are textures.
        /// </summary>
        public Target(int width, int height, uint colourFormat, bool depth, int samples)
        {
            Width = width;
            Height = height;
            Samples = samples;
            GL.GenFramebuffers(1, out Fbo);
            GL.BindFramebuffer(GL.FRAMEBUFFER, Fbo);
            if (samples > 1)
            {
                if (colourFormat != 0)
                {
                    GL.GenRenderbuffers(1, out ColorBuffer);
                    GL.BindRenderbuffer(GL.RENDERBUFFER, ColorBuffer);
                    GL.RenderbufferStorageMultisample(GL.RENDERBUFFER, samples, colourFormat, width, height);
                    GL.FramebufferRenderbuffer(GL.FRAMEBUFFER, GL.COLOR_ATTACHMENT0, GL.RENDERBUFFER, ColorBuffer);
                }
                if (depth)
                {
                    GL.GenRenderbuffers(1, out DepthBuffer);
                    GL.BindRenderbuffer(GL.RENDERBUFFER, DepthBuffer);
                    GL.RenderbufferStorageMultisample(GL.RENDERBUFFER, samples, GL.DEPTH_COMPONENT24, width, height);
                    GL.FramebufferRenderbuffer(GL.FRAMEBUFFER, GL.DEPTH_ATTACHMENT, GL.RENDERBUFFER, DepthBuffer);
                }
            }
            else
            {
                if (colourFormat != 0)
                {
                    uint type = colourFormat == GL.RGBA8 || colourFormat == GL.SRGB8_ALPHA8 || colourFormat == GL.R8 ? GL.UNSIGNED_BYTE : GL.HALF_FLOAT;
                    Color = GL.Texture(width, height, colourFormat, colourFormat == GL.R8 ? GL.RED : GL.RGBA, type, null, GL.LINEAR, GL.CLAMP_TO_EDGE);
                    GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.COLOR_ATTACHMENT0, GL.TEXTURE_2D, Color, 0);
                }
                if (depth)
                {
                    Depth = GL.Texture(width, height, GL.DEPTH_COMPONENT24, GL.DEPTH_COMPONENT, GL.FLOAT, null, GL.NEAREST, GL.CLAMP_TO_EDGE);
                    GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.DEPTH_ATTACHMENT, GL.TEXTURE_2D, Depth, 0);
                }
            }
            if (colourFormat == 0) GL.DrawBuffers(1, new uint[] { 0 }); // GL_NONE
            uint status = GL.CheckFramebufferStatus(GL.FRAMEBUFFER);
            GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
            if (status != GL.FRAMEBUFFER_COMPLETE) throw new NotSupportedException("Framebuffer incomplete: 0x" + status.ToString("X"));
        }

        public void Bind()
        {
            GL.BindFramebuffer(GL.FRAMEBUFFER, Fbo);
            GL.Viewport(0, 0, Width, Height);
        }

        public void Dispose()
        {
            if (Color != 0) GL.DeleteTextures(1, ref Color);
            if (Depth != 0) GL.DeleteTextures(1, ref Depth);
            if (ColorBuffer != 0) GL.DeleteRenderbuffers(1, ref ColorBuffer);
            if (DepthBuffer != 0) GL.DeleteRenderbuffers(1, ref DepthBuffer);
            if (Fbo != 0) GL.DeleteFramebuffers(1, ref Fbo);
        }
    }
}
