using System;

namespace Savers
{
    internal struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);

        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }
        public static Vec3 operator *(Vec3 a, float s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator *(float s, Vec3 a) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator /(Vec3 a, float s) { return new Vec3(a.X / s, a.Y / s, a.Z / s); }

        public static float Dot(Vec3 a, Vec3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static Vec3 Cross(Vec3 a, Vec3 b) { return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) { return a + (b - a) * t; }

        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public float LengthSquared { get { return X * X + Y * Y + Z * Z; } }

        public Vec3 Normalized
        {
            get
            {
                float length = Length;
                return length > 1e-8f ? this / length : new Vec3(0, 0, 0);
            }
        }

        public override string ToString() { return string.Format("({0:0.###}, {1:0.###}, {2:0.###})", X, Y, Z); }
    }

    /// <summary>A 4x4 matrix, column-major as OpenGL wants it.</summary>
    internal sealed class Mat4
    {
        public readonly float[] M = new float[16];

        public float this[int row, int column]
        {
            get { return M[column * 4 + row]; }
            set { M[column * 4 + row] = value; }
        }

        public static Mat4 Identity()
        {
            Mat4 m = new Mat4();
            m.M[0] = m.M[5] = m.M[10] = m.M[15] = 1;
            return m;
        }

        public static Mat4 operator *(Mat4 a, Mat4 b)
        {
            Mat4 r = new Mat4();
            for (int c = 0; c < 4; c++)
                for (int row = 0; row < 4; row++)
                {
                    float sum = 0;
                    for (int k = 0; k < 4; k++) sum += a.M[k * 4 + row] * b.M[c * 4 + k];
                    r.M[c * 4 + row] = sum;
                }
            return r;
        }

        public Vec3 TransformPoint(Vec3 p)
        {
            float x = M[0] * p.X + M[4] * p.Y + M[8] * p.Z + M[12];
            float y = M[1] * p.X + M[5] * p.Y + M[9] * p.Z + M[13];
            float z = M[2] * p.X + M[6] * p.Y + M[10] * p.Z + M[14];
            float w = M[3] * p.X + M[7] * p.Y + M[11] * p.Z + M[15];
            return Math.Abs(w) > 1e-8f ? new Vec3(x / w, y / w, z / w) : new Vec3(x, y, z);
        }

        public static Mat4 Perspective(float fovY, float aspect, float near, float far)
        {
            float f = 1f / (float)Math.Tan(fovY / 2);
            Mat4 m = new Mat4();
            m[0, 0] = f / aspect;
            m[1, 1] = f;
            m[2, 2] = (far + near) / (near - far);
            m[2, 3] = 2 * far * near / (near - far);
            m[3, 2] = -1;
            return m;
        }

        public static Mat4 Ortho(float left, float right, float bottom, float top, float near, float far)
        {
            Mat4 m = Identity();
            m[0, 0] = 2 / (right - left);
            m[1, 1] = 2 / (top - bottom);
            m[2, 2] = -2 / (far - near);
            m[0, 3] = -(right + left) / (right - left);
            m[1, 3] = -(top + bottom) / (top - bottom);
            m[2, 3] = -(far + near) / (far - near);
            return m;
        }

        public static Mat4 LookAt(Vec3 eye, Vec3 target, Vec3 up)
        {
            Vec3 f = (target - eye).Normalized;
            Vec3 s = Vec3.Cross(f, up).Normalized;
            Vec3 u = Vec3.Cross(s, f);
            Mat4 m = Identity();
            m[0, 0] = s.X; m[0, 1] = s.Y; m[0, 2] = s.Z;
            m[1, 0] = u.X; m[1, 1] = u.Y; m[1, 2] = u.Z;
            m[2, 0] = -f.X; m[2, 1] = -f.Y; m[2, 2] = -f.Z;
            m[0, 3] = -Vec3.Dot(s, eye);
            m[1, 3] = -Vec3.Dot(u, eye);
            m[2, 3] = Vec3.Dot(f, eye);
            return m;
        }

        /// <summary>Columns are the given axes, then the origin.</summary>
        public static Mat4 Basis(Vec3 x, Vec3 y, Vec3 z, Vec3 origin)
        {
            Mat4 m = Identity();
            m[0, 0] = x.X; m[1, 0] = x.Y; m[2, 0] = x.Z;
            m[0, 1] = y.X; m[1, 1] = y.Y; m[2, 1] = y.Z;
            m[0, 2] = z.X; m[1, 2] = z.Y; m[2, 2] = z.Z;
            m[0, 3] = origin.X; m[1, 3] = origin.Y; m[2, 3] = origin.Z;
            return m;
        }

        public static Mat4 Translation(Vec3 t)
        {
            Mat4 m = Identity();
            m[0, 3] = t.X; m[1, 3] = t.Y; m[2, 3] = t.Z;
            return m;
        }

        public static Mat4 Scale(float x, float y, float z)
        {
            Mat4 m = Identity();
            m[0, 0] = x; m[1, 1] = y; m[2, 2] = z;
            return m;
        }

        public static Mat4 RotationY(float radians)
        {
            Mat4 m = Identity();
            float c = (float)Math.Cos(radians), s = (float)Math.Sin(radians);
            m[0, 0] = c; m[0, 2] = s;
            m[2, 0] = -s; m[2, 2] = c;
            return m;
        }

        public Mat4 Inverse()
        {
            float[] a = M, inv = new float[16];
            inv[0] = a[5] * a[10] * a[15] - a[5] * a[11] * a[14] - a[9] * a[6] * a[15] + a[9] * a[7] * a[14] + a[13] * a[6] * a[11] - a[13] * a[7] * a[10];
            inv[4] = -a[4] * a[10] * a[15] + a[4] * a[11] * a[14] + a[8] * a[6] * a[15] - a[8] * a[7] * a[14] - a[12] * a[6] * a[11] + a[12] * a[7] * a[10];
            inv[8] = a[4] * a[9] * a[15] - a[4] * a[11] * a[13] - a[8] * a[5] * a[15] + a[8] * a[7] * a[13] + a[12] * a[5] * a[11] - a[12] * a[7] * a[9];
            inv[12] = -a[4] * a[9] * a[14] + a[4] * a[10] * a[13] + a[8] * a[5] * a[14] - a[8] * a[6] * a[13] - a[12] * a[5] * a[10] + a[12] * a[6] * a[9];
            inv[1] = -a[1] * a[10] * a[15] + a[1] * a[11] * a[14] + a[9] * a[2] * a[15] - a[9] * a[3] * a[14] - a[13] * a[2] * a[11] + a[13] * a[3] * a[10];
            inv[5] = a[0] * a[10] * a[15] - a[0] * a[11] * a[14] - a[8] * a[2] * a[15] + a[8] * a[3] * a[14] + a[12] * a[2] * a[11] - a[12] * a[3] * a[10];
            inv[9] = -a[0] * a[9] * a[15] + a[0] * a[11] * a[13] + a[8] * a[1] * a[15] - a[8] * a[3] * a[13] - a[12] * a[1] * a[11] + a[12] * a[3] * a[9];
            inv[13] = a[0] * a[9] * a[14] - a[0] * a[10] * a[13] - a[8] * a[1] * a[14] + a[8] * a[2] * a[13] + a[12] * a[1] * a[10] - a[12] * a[2] * a[9];
            inv[2] = a[1] * a[6] * a[15] - a[1] * a[7] * a[14] - a[5] * a[2] * a[15] + a[5] * a[3] * a[14] + a[13] * a[2] * a[7] - a[13] * a[3] * a[6];
            inv[6] = -a[0] * a[6] * a[15] + a[0] * a[7] * a[14] + a[4] * a[2] * a[15] - a[4] * a[3] * a[14] - a[12] * a[2] * a[7] + a[12] * a[3] * a[6];
            inv[10] = a[0] * a[5] * a[15] - a[0] * a[7] * a[13] - a[4] * a[1] * a[15] + a[4] * a[3] * a[13] + a[12] * a[1] * a[7] - a[12] * a[3] * a[5];
            inv[14] = -a[0] * a[5] * a[14] + a[0] * a[6] * a[13] + a[4] * a[1] * a[14] - a[4] * a[2] * a[13] - a[12] * a[1] * a[6] + a[12] * a[2] * a[5];
            inv[3] = -a[1] * a[6] * a[11] + a[1] * a[7] * a[10] + a[5] * a[2] * a[11] - a[5] * a[3] * a[10] - a[9] * a[2] * a[7] + a[9] * a[3] * a[6];
            inv[7] = a[0] * a[6] * a[11] - a[0] * a[7] * a[10] - a[4] * a[2] * a[11] + a[4] * a[3] * a[10] + a[8] * a[2] * a[7] - a[8] * a[3] * a[6];
            inv[11] = -a[0] * a[5] * a[11] + a[0] * a[7] * a[9] + a[4] * a[1] * a[11] - a[4] * a[3] * a[9] - a[8] * a[1] * a[7] + a[8] * a[3] * a[5];
            inv[15] = a[0] * a[5] * a[10] - a[0] * a[6] * a[9] - a[4] * a[1] * a[10] + a[4] * a[2] * a[9] + a[8] * a[1] * a[6] - a[8] * a[2] * a[5];
            float det = a[0] * inv[0] + a[1] * inv[4] + a[2] * inv[8] + a[3] * inv[12];
            Mat4 r = new Mat4();
            float k = Math.Abs(det) > 1e-20f ? 1f / det : 0;
            for (int i = 0; i < 16; i++) r.M[i] = inv[i] * k;
            return r;
        }
    }

    /// <summary>Smooth value noise for procedural shapes, the same on every run for a seed.</summary>
    internal sealed class Noise
    {
        readonly float[] values = new float[256];
        readonly int[] perm = new int[512];

        public Noise(int seed)
        {
            Random random = new Random(seed);
            for (int i = 0; i < 256; i++)
            {
                values[i] = (float)random.NextDouble() * 2 - 1;
                perm[i] = i;
            }
            for (int i = 255; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int t = perm[i]; perm[i] = perm[j]; perm[j] = t;
            }
            for (int i = 0; i < 256; i++) perm[256 + i] = perm[i];
        }

        float Lattice(int x, int y, int z) { return values[perm[perm[perm[x & 255] + (y & 255)] + (z & 255)]]; }

        static float Fade(float t) { return t * t * t * (t * (t * 6 - 15) + 10); }

        /// <summary>Value noise in -1..1.</summary>
        public float At(float x, float y, float z)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y), iz = (int)Math.Floor(z);
            float fx = Fade(x - ix), fy = Fade(y - iy), fz = Fade(z - iz);
            float a = Lerp(Lattice(ix, iy, iz), Lattice(ix + 1, iy, iz), fx);
            float b = Lerp(Lattice(ix, iy + 1, iz), Lattice(ix + 1, iy + 1, iz), fx);
            float c = Lerp(Lattice(ix, iy, iz + 1), Lattice(ix + 1, iy, iz + 1), fx);
            float d = Lerp(Lattice(ix, iy + 1, iz + 1), Lattice(ix + 1, iy + 1, iz + 1), fx);
            return Lerp(Lerp(a, b, fy), Lerp(c, d, fy), fz);
        }

        /// <summary>Sum of octaves, each twice as fine and half as strong.</summary>
        public float Fractal(float x, float y, float z, int octaves)
        {
            float sum = 0, amplitude = 0.5f, frequency = 1;
            for (int i = 0; i < octaves; i++)
            {
                sum += At(x * frequency, y * frequency, z * frequency) * amplitude;
                frequency *= 2.03f;
                amplitude *= 0.5f;
            }
            return sum;
        }

        static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    }
}
