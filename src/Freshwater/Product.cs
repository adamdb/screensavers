using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

[assembly: AssemblyTitle("Freshwater Tank")]
[assembly: AssemblyDescription("A screen saver of an Amazon blackwater aquarium in 3D")]
[assembly: AssemblyProduct("Freshwater Tank")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Savers
{
    internal static class Product
    {
        public const string Name = "Freshwater Tank";
        public const string KeyPath = @"Software\ToasterFlock\Freshwater Tank";

        public static readonly Option[] Options =
        {
            Option.Slider("Fish", "&Fish", 6, 60, 26, 2),
            Option.Slider("Speed", "&Speed", 1, 10, 5, 1)
        };

        public static bool WantsDesktop(Settings settings) { return false; }

        public static Scene CreateScene(SceneContext context) { return new RiverScene(context); }

        public static void DrawIcon(Graphics g, int size)
        {
            SizeF cell = AquaArt.FishCell[AquaArt.Angel];
            float unit = size / cell.Width;
            g.TranslateTransform(size / 2f, size / 2f);
            g.ScaleTransform(unit, unit);
            AquaArt.DrawFish(g, AquaArt.Angel, 0.1f, 1f);
        }

        /// <summary>Every fish frame, then the jellyfish, the weed and the bubbles.</summary>
        public static Bitmap DrawSheet(float unit)
        {
            using (SpriteSheet fish = AquaArt.FishSheet(unit))
            using (SpriteSheet jelly = AquaArt.JellySheet(unit))
            using (SpriteSheet weeds = AquaArt.WeedSheet(unit * 0.5f))
            using (SpriteSheet bubbles = AquaArt.BubbleSheet(unit * 2))
            {
                SpriteSheet[] parts = { fish, jelly, weeds, bubbles };
                int width = 0, height = 0;
                foreach (SpriteSheet part in parts)
                {
                    width = Math.Max(width, part.Surface.Width);
                    height += part.Surface.Height + 8;
                }
                Bitmap sheet = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(sheet))
                {
                    g.Clear(Paint.Rgb(AquaArt.WaterTone));
                    int y = 0;
                    foreach (SpriteSheet part in parts)
                    {
                        using (Bitmap view = part.Surface.Wrap(PixelFormat.Format32bppPArgb))
                            g.DrawImageUnscaled(view, 0, y);
                        y += part.Surface.Height + 8;
                    }
                }
                return sheet;
            }
        }
    }
}
