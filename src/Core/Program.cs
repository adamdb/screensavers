using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Savers
{
    internal static class Program
    {
        // Launching a saver by hand leaves the mouse still drifting and a key still held,
        // so input is ignored while things settle and small pointer wobbles never count.
        const int SettleMilliseconds = 1200;

        static readonly Stopwatch uptime = Stopwatch.StartNew();
        static int pointerSlack = 24;
        static bool quit;
        static bool pointerSeen;
        static Point pointerStart;

        public static void Quit() { quit = true; }

        /// <summary>True while /bench runs: scenes then wait for the graphics card each frame so its time is counted.</summary>
        public static bool Measuring { get; private set; }

        public static bool Settling { get { return uptime.ElapsedMilliseconds < SettleMilliseconds; } }

        public static void PointerAt(Point position)
        {
            if (!pointerSeen)
            {
                pointerSeen = true;
                pointerStart = position;
            }
            else if (Math.Abs(position.X - pointerStart.X) > pointerSlack || Math.Abs(position.Y - pointerStart.Y) > pointerSlack)
            {
                quit = true;
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                return Run(args);
            }
            catch (Exception ex)
            {
                // A screen saver must never leave an error dialog on a locked, idle machine.
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), Product.Name.Replace(" ", "") + "-error.txt"), ex.ToString()); }
                catch (Exception) { }
                return 1;
            }
        }

        static int Run(string[] args)
        {
            // Windows starts a saver with /s (run), /p <hwnd> (preview) or /c[:<hwnd>] (settings).
            string verb = "c", value = null;
            if (args.Length > 0)
            {
                string first = args[0].Trim();
                if (first.StartsWith("/") || first.StartsWith("-")) first = first.Substring(1);
                int colon = first.IndexOf(':');
                if (colon >= 0)
                {
                    value = first.Substring(colon + 1);
                    first = first.Substring(0, colon);
                }
                else if (args.Length > 1)
                {
                    value = args[1];
                }
                verb = first.ToLowerInvariant();
            }

            switch (verb)
            {
                case "s": return RunFullScreen();
                case "p":
                case "l": return RunPreview(ParseHandle(value));
                case "sheet": return DumpSheet(args);
                case "frame": return DumpFrame(args);
                case "icon": return DumpIcon(args);
                case "bench": return RunBench(args);
                case "capturetest": return CaptureTest(args);
                default: return RunSettings(ParseHandle(value));
            }
        }

        static IntPtr ParseHandle(string text)
        {
            long handle;
            return text != null && long.TryParse(text.Trim(), out handle) ? new IntPtr(handle) : IntPtr.Zero;
        }

        // ------------------------------------------------------------------ modes

        static SceneContext Context(int width, int height, Settings settings, int seed, Surface desktop)
        {
            SceneContext context = new SceneContext();
            context.Width = Math.Max(1, width);
            context.Height = Math.Max(1, height);
            context.Settings = settings;
            context.Seed = seed;
            context.Desktop = desktop;
            return context;
        }

        static int RunFullScreen()
        {
            Native.SetDpiAwareness(true);
            Settings settings = Settings.Load();
            Screen[] screens = Screen.AllScreens;

            // Anything that starts from the picture on screen has to take it before any
            // window of ours covers it.
            Surface[] desktops = new Surface[screens.Length];
            if (Product.WantsDesktop(settings))
            {
                for (int i = 0; i < screens.Length; i++)
                {
                    try { desktops[i] = Native.CaptureScreen(screens[i].Bounds); }
                    catch (Exception) { desktops[i] = null; }
                }
            }

            List<SaverWindow> windows = new List<SaverWindow>();
            int seed = Environment.TickCount;
            for (int i = 0; i < screens.Length; i++)
            {
                Rectangle bounds = screens[i].Bounds;
                pointerSlack = Math.Max(pointerSlack, bounds.Height / 45);
                Scene scene = Product.CreateScene(Context(bounds.Width, bounds.Height, settings, seed += 7919, desktops[i]));
                windows.Add(new SaverWindow(bounds, IntPtr.Zero, WindowRole.FullScreen, scene));
            }
            if (windows.Count > 0) Native.SetForegroundWindow(windows[0].Handle);
            uptime.Restart(); // the settling time counts from when the saver appears
            Loop(windows, IntPtr.Zero, 0, null);
            return 0;
        }

        static int RunPreview(IntPtr parent)
        {
            if (parent == IntPtr.Zero || !Native.IsWindow(parent)) return 1;
            Native.MatchDpiAwareness(parent);
            Native.RECT rect;
            if (!Native.GetClientRect(parent, out rect)) return 1;
            Rectangle bounds = new Rectangle(0, 0, Math.Max(1, rect.Right - rect.Left), Math.Max(1, rect.Bottom - rect.Top));
            Scene scene = Product.CreateScene(Context(bounds.Width, bounds.Height, Settings.Load(), Environment.TickCount, null));
            List<SaverWindow> windows = new List<SaverWindow>();
            windows.Add(new SaverWindow(bounds, parent, WindowRole.Preview, scene));
            Loop(windows, parent, 0, null);
            return 0;
        }

        static int RunSettings(IntPtr owner)
        {
            Native.SetDpiAwareness(false);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (ConfigForm form = new ConfigForm(Settings.Load()))
            {
                if (owner == IntPtr.Zero || !Native.IsWindow(owner))
                {
                    form.ShowDialog();
                    return 0;
                }

                // The owner belongs to another program, which is free to close while this
                // dialog is up. Windows then destroys the dialog with it, but the modal loop
                // would wait for ever for a result, leaving an invisible process behind that
                // keeps the .scr file locked. So watch the owner and leave when it goes.
                using (System.Windows.Forms.Timer watch = new System.Windows.Forms.Timer())
                {
                    watch.Interval = 250;
                    watch.Tick += delegate { if (!Native.IsWindow(owner)) Environment.Exit(0); };
                    watch.Start();
                    form.ShowDialog(new WindowHandle(owner));
                }
            }
            return 0;
        }

        /// <summary>
        /// One pass per display refresh: pump messages, step and draw every window, then
        /// wait for the compositor so motion stays in step with the screen.
        /// </summary>
        static void Loop(List<SaverWindow> windows, IntPtr parent, double seconds, List<double> frameCosts)
        {
            Stopwatch clock = Stopwatch.StartNew();
            double previous = 0;
            try
            {
                while (!quit)
                {
                    Application.DoEvents();
                    if (quit) break;
                    if (parent != IntPtr.Zero && !Native.IsWindow(parent)) break;

                    double now = clock.Elapsed.TotalSeconds;
                    if (seconds > 0 && now >= seconds) break;
                    float dt = (float)Math.Min(0.1, now - previous);
                    previous = now;

                    bool any = false;
                    foreach (SaverWindow window in windows)
                    {
                        if (!window.Alive) continue;
                        window.Frame(dt);
                        any = true;
                    }
                    if (!any) break;

                    double cost = clock.Elapsed.TotalSeconds - now;
                    if (frameCosts != null) frameCosts.Add(cost);

                    // DwmFlush returns at once when the display is asleep or composition is
                    // unavailable; sleep in that case rather than spin a core.
                    bool flushed = Native.DwmFlush() == 0;
                    if (!flushed || clock.Elapsed.TotalSeconds - now < 0.004) Thread.Sleep(10);
                }
            }
            finally
            {
                foreach (SaverWindow window in windows) window.Dispose();
            }
        }

        // ----------------------------------------------- developer switches (no UI)

        static readonly System.Globalization.CultureInfo Invariant = System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>/sheet out.png [unit] — the product's sprites, for checking the artwork.</summary>
        static int DumpSheet(string[] args)
        {
            float unit = args.Length > 2 ? float.Parse(args[2], Invariant) : 1f;
            using (Bitmap sheet = Product.DrawSheet(unit))
                sheet.Save(args[1], ImageFormat.Png);
            return 0;
        }

        /// <summary>
        /// /frame out.png width height [seconds[,seconds...]] [Key=value ...] — runs a scene
        /// in memory at 60 steps a second and saves the picture at each time given. Products
        /// that start from the desktop get a made-up one. Timings go to out.png.txt.
        /// </summary>
        static int DumpFrame(string[] args)
        {
            string output = args[1];
            int width = int.Parse(args[2]), height = int.Parse(args[3]);
            string[] times = (args.Length > 4 ? args[4] : "20").Split(',');
            Settings settings = Settings.Load();
            for (int i = 5; i < args.Length; i++) settings.Assign(args[i]);

            Surface desktop = Product.WantsDesktop(settings) ? DevArt.FakeDesktop(width, height) : null;
            Stopwatch watch = Stopwatch.StartNew();
            using (Scene scene = Product.CreateScene(Context(width, height, settings, 12345, desktop)))
            {
                double buildMs = watch.Elapsed.TotalMilliseconds;
                double stepSeconds = 0;
                int steps = 0;
                foreach (string time in times)
                {
                    double seconds = double.Parse(time, Invariant);
                    while (steps < seconds * 60)
                    {
                        long start = Stopwatch.GetTimestamp();
                        scene.Step(1f / 60f);
                        stepSeconds += (Stopwatch.GetTimestamp() - start) / (double)Stopwatch.Frequency;
                        steps++;
                    }
                    string path = times.Length == 1 ? output : Path.Combine(Path.GetDirectoryName(output),
                        Path.GetFileNameWithoutExtension(output) + "-" + time + "s" + Path.GetExtension(output));
                    using (Bitmap view = scene.Snapshot())
                        view.Save(path, ImageFormat.Png);
                }
                File.WriteAllText(output + ".txt", string.Format(Invariant,
                    "{0}x{1}: built in {2:0} ms; {3} steps, {4:0.00} ms each on average; drawn with {5}{6}",
                    width, height, buildMs, steps, steps == 0 ? 0 : stepSeconds / steps * 1000, scene.Describe(), Environment.NewLine));
            }
            return 0;
        }

        /// <summary>/icon out.ico — writes the application icon from the product's artwork.</summary>
        static int DumpIcon(string[] args)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 256 };
            List<byte[]> images = new List<byte[]>();
            foreach (int size in sizes)
            {
                using (Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                using (Graphics g = Graphics.FromImage(bitmap))
                using (MemoryStream stream = new MemoryStream())
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    Product.DrawIcon(g, size);
                    bitmap.Save(stream, ImageFormat.Png);
                    images.Add(stream.ToArray());
                }
            }
            using (BinaryWriter writer = new BinaryWriter(File.Create(args[1])))
            {
                writer.Write((short)0);
                writer.Write((short)1);
                writer.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    writer.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    writer.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((short)1);
                    writer.Write((short)32);
                    writer.Write(images[i].Length);
                    writer.Write(offset);
                    offset += images[i].Length;
                }
                foreach (byte[] image in images) writer.Write(image);
            }
            return 0;
        }

        /// <summary>
        /// /bench log.txt [seconds] [width height] [Key=value ...] — drives a real window
        /// through the real loop, parked off-screen so nothing appears, and logs frame timings.
        /// </summary>
        static int RunBench(string[] args)
        {
            Native.SetDpiAwareness(true);
            Measuring = true;
            double seconds = args.Length > 2 ? double.Parse(args[2], Invariant) : 3;
            int width = args.Length > 4 ? int.Parse(args[3]) : 1920;
            int height = args.Length > 4 ? int.Parse(args[4]) : 1080;
            Settings settings = Settings.Load();
            for (int i = 5; i < args.Length; i++) settings.Assign(args[i]);

            Stopwatch setup = Stopwatch.StartNew();
            Surface desktop = Product.WantsDesktop(settings) ? DevArt.FakeDesktop(width, height) : null;
            Scene scene = Product.CreateScene(Context(width, height, settings, 12345, desktop));
            List<SaverWindow> windows = new List<SaverWindow>();
            windows.Add(new SaverWindow(new Rectangle(-30000, -30000, width, height), IntPtr.Zero, WindowRole.Detached, scene));
            double setupMs = setup.Elapsed.TotalMilliseconds;

            List<double> costs = new List<double>();
            Loop(windows, IntPtr.Zero, seconds, costs);
            costs.Sort();
            double total = 0;
            foreach (double cost in costs) total += cost;
            string report = costs.Count == 0 ? "no frames" : string.Format(Invariant,
                "{0}x{1}: setup {2:0} ms, {3} frames in {4:0.0} s ({5:0.0} fps), work per frame avg {6:0.00} ms, median {7:0.00} ms, worst {8:0.00} ms; {9}",
                width, height, setupMs, costs.Count, seconds, costs.Count / seconds,
                total / costs.Count * 1000, costs[costs.Count / 2] * 1000, costs[costs.Count - 1] * 1000, scene.Describe());
            File.WriteAllText(args[1], report + Environment.NewLine);
            return 0;
        }

        /// <summary>
        /// /capturetest log.txt — checks that screen capture works on every monitor. It
        /// keeps nothing: it writes only sizes and how much of each capture was not black.
        /// </summary>
        static int CaptureTest(string[] args)
        {
            Native.SetDpiAwareness(true);
            System.Text.StringBuilder report = new System.Text.StringBuilder();
            foreach (Screen screen in Screen.AllScreens)
            {
                Stopwatch watch = Stopwatch.StartNew();
                using (Surface capture = Native.CaptureScreen(screen.Bounds))
                {
                    double ms = watch.Elapsed.TotalMilliseconds;
                    int lit = 0, samples = 0;
                    for (int y = 0; y < capture.Height; y += 7)
                        for (int x = 0; x < capture.Width; x += 7, samples++)
                            if (capture.Pixel(x, y) != 0) lit++;
                    report.AppendFormat(Invariant, "{0} {1}x{2}: captured in {3:0} ms, {4:0.0}% of samples not black{5}",
                        screen.Primary ? "primary" : "other", capture.Width, capture.Height, ms, 100.0 * lit / samples, Environment.NewLine);
                }
            }
            File.WriteAllText(args[1], report.ToString());
            return 0;
        }
    }
}
