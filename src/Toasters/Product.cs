using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

[assembly: AssemblyTitle("Toaster Flock")]
[assembly: AssemblyDescription("A screen saver of winged toasters and toast")]
[assembly: AssemblyProduct("Toaster Flock")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace Savers
{
    internal static class Product
    {
        public const string Name = "Toaster Flock";
        public const string KeyPath = @"Software\ToasterFlock";

        // Stored by position, so new choices go on the end.
        public const int StyleAssorted = 4, StyleRetro = 5;
        public static readonly string[] StyleNames = { "Light", "Golden", "Dark", "Burnt", "Assorted", "Retro pixels" };

        // "Toast" is the style's first name, kept so an existing choice carries over.
        public static readonly Option[] Options =
        {
            Option.Slider("Count", "&Flock size", 4, 40, 18, 4),
            Option.Slider("Speed", "&Speed", 1, 10, 5, 1),
            Option.Choice("Toast", "St&yle", StyleAssorted, StyleNames)
        };

        public static bool WantsDesktop(Settings settings) { return false; }

        public static Scene CreateScene(SceneContext context) { return new ToasterScene(context); }

        /// <summary>The artwork styles a style choice puts on screen.</summary>
        public static int[] ArtStyles(int style)
        {
            if (style == StyleAssorted) return new[] { Art.Light, Art.Golden, Art.Dark, Art.Burnt };
            if (style == StyleRetro) return new[] { Art.Retro };
            return new[] { style };
        }

        public static void DrawIcon(Graphics g, int size)
        {
            float unit = size / Art.CellW;
            g.TranslateTransform(0, (size - Art.CellH * unit) / 2f);
            Art.DrawCell(g, Art.Light, Art.WingFrames - 3, 0, 0, size, size, unit);
        }

        /// <summary>Every sprite frame, one row per style.</summary>
        public static Bitmap DrawSheet(float unit)
        {
            int cw = (int)Math.Ceiling(Art.CellW * unit), ch = (int)Math.Ceiling(Art.CellH * unit);
            Bitmap sheet = new Bitmap(cw * Art.Columns, ch * Art.Styles, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(sheet))
            using (Pen grid = new Pen(Color.FromArgb(60, 70, 95)))
            {
                g.Clear(Color.FromArgb(8, 10, 18));
                for (int style = 0; style < Art.Styles; style++)
                {
                    for (int column = 0; column < Art.Columns; column++)
                    {
                        g.DrawRectangle(grid, column * cw, style * ch, cw - 1, ch - 1);
                        Art.DrawCell(g, style, column, column * cw, style * ch, cw, ch, unit);
                    }
                }
            }
            return sheet;
        }
    }
}
