using System;
using System.Collections.Generic;
using System.Drawing;

namespace Savers
{
    /// <summary>
    /// The flock for one screen. Only the rectangles that changed are erased, redrawn and
    /// copied to the window each frame.
    /// </summary>
    internal sealed class ToasterScene : Scene
    {
        readonly Surface[] atlas = new Surface[Flock.Layers];
        readonly int[] cellW = new int[Flock.Layers];
        readonly int[] cellH = new int[Flock.Layers];
        readonly Flock flock;

        public ToasterScene(SceneContext context) : base(context.Width, context.Height)
        {
            int[] styles = Product.ArtStyles(context.Settings["Toast"]);

            // The nearest toasters stand about a fifth of the screen tall.
            // In the Settings dialog's thumbnail that would be a smudge, so draw them larger there.
            float unit = Height * (context.Small ? 0.32f : 0.20f) / Art.CellH;
            for (int layer = 0; layer < Flock.Layers; layer++)
                atlas[layer] = Art.BuildAtlas(unit * Flock.LayerScale[layer], Flock.LayerBrightness[layer],
                    styles, out cellW[layer], out cellH[layer]);

            flock = new Flock(Width, Height, cellW, cellH, context.Settings["Count"], context.Settings["Speed"], styles.Length, context.Seed);
        }

        protected override void Update(float dt)
        {
            foreach (Flyer flyer in flock.Flyers)
                if (flyer.HasLast) Restore(null, flyer.Last);

            flock.Step(dt);

            foreach (Flyer flyer in flock.DrawOrder())
            {
                int cw = cellW[flyer.Layer], ch = cellH[flyer.Layer];
                Rectangle now = new Rectangle((int)Math.Round(flyer.X), (int)Math.Round(flyer.Y), cw, ch);
                Native.AlphaBlend(Back.Dc, now.X, now.Y, cw, ch, atlas[flyer.Layer].Dc, flyer.Frame * cw, flyer.Row * ch, cw, ch, Over);
                Moved(ref flyer.Last, ref flyer.HasLast, now);
            }
        }

        public override void Dispose()
        {
            foreach (Surface surface in atlas) surface.Dispose();
            base.Dispose();
        }
    }
}
