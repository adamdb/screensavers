using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

[assembly: AssemblyTitle("Mowing Day")]
[assembly: AssemblyDescription("A screen saver that mows your desktop into a striped lawn")]
[assembly: AssemblyProduct("Mowing Day")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Savers
{
    internal static class Product
    {
        public const string Name = "Mowing Day";
        public const string KeyPath = @"Software\ToasterFlock\Mowing Day";

        public const int StartDesktop = 0, StartLawn = 1;

        public static readonly Option[] Options =
        {
            Option.Slider("Speed", "&Speed", 1, 10, 5, 1),
            Option.Choice("Start", "Start &with", StartDesktop, "Your desktop", "Overgrown lawn")
        };

        public static bool WantsDesktop(Settings settings) { return settings["Start"] == StartDesktop; }

        public static Scene CreateScene(SceneContext context) { return new MowerScene(context); }

        public static void DrawIcon(Graphics g, int size)
        {
            float unit = size / 168f;
            g.TranslateTransform(size / 2f - 3 * unit, size / 2f);
            g.ScaleTransform(unit, unit);
            MowerArt.DrawMower(g, -35);
        }

        /// <summary>The mower at twelve headings, then the four kinds of lawn.</summary>
        public static Bitmap DrawSheet(float unit)
        {
            int cell = (int)Math.Ceiling(MowerArt.Cell * unit);
            int tile = (int)(cell * 1.5f);
            Bitmap sheet = new Bitmap(cell * 6, cell * 2 + tile, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Paint.Rgb(0x4A8A33));
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                for (int i = 0; i < 12; i++)
                {
                    System.Drawing.Drawing2D.GraphicsState state = g.Save();
                    g.TranslateTransform((i % 6) * cell + cell / 2f, (i / 6) * cell + cell / 2f);
                    g.ScaleTransform(unit, unit);
                    MowerArt.DrawMower(g, i * 30);
                    g.Restore(state);
                }
                for (int kind = 0; kind < MowerArt.Lawns; kind++)
                {
                    using (Surface lawn = MowerArt.Tile(kind, tile, unit, 7 + kind))
                    using (Bitmap view = lawn.Wrap(PixelFormat.Format32bppRgb))
                        g.DrawImageUnscaled(view, kind * tile, cell * 2);
                }
            }
            return sheet;
        }
    }
}
