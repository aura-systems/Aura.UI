// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Drawing;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Skins
{
    /// <summary>
    /// Draws the frames of a skin on a canvas: each region of a frame at its place, or stretched
    /// between the ones that keep their own pixels (nine-slice drawing), or a frame that is one
    /// picture at its own size.
    /// </summary>
    public static class FrameDrawing
    {
        /// <summary>Draws a frame over that rectangle of the canvas, blending. Nothing for no frame.</summary>
        public static void Draw(Canvas canvas, Frame? frame, int x, int y, int width, int height)
        {
            if (frame is null)
            {
                return;
            }

            foreach (Frame.Region region in frame.Regions)
            {
                // A null dereference is a fatal #PF in gen3: skip a region the theme left incomplete.
                Bounds source = region.SourceRegion;
                if (region.Texture is null || source is null)
                {
                    continue;
                }

                // A component smaller than its borders leaves a stretched region no room.
                System.Drawing.Rectangle destination = Place(frame, region, width, height);
                if (destination.Width > 0 && destination.Height > 0)
                {
                    destination.Offset(x, y);
                    canvas.DrawImage(region.Texture, destination, new System.Drawing.Rectangle(source.Left, source.Top, source.Width, source.Height));
                }
            }
        }

        /// <summary>Draws a frame that is one picture, at its own size, its top left corner at (x, y).</summary>
        /// <param name="opacity">255 as the skin has it, less for what cannot be used now.</param>
        public static void DrawPicture(Canvas canvas, Frame? frame, int x, int y, byte opacity = 255)
        {
            if (frame is null || frame.Regions.Length == 0)
            {
                return;
            }

            Frame.Region region = frame.Regions[0];
            Bounds source = region.SourceRegion;
            if (region.Texture is null || source is null)
            {
                return;
            }

            canvas.DrawImage(
                region.Texture,
                new System.Drawing.Rectangle(x, y, source.Width, source.Height),
                new System.Drawing.Rectangle(source.Left, source.Top, source.Width, source.Height),
                opacity);
        }

        /// <summary>Where a region goes in a frame of that size.</summary>
        private static System.Drawing.Rectangle Place(Frame frame, Frame.Region region, int frameWidth, int frameHeight)
        {
            int x = 0;
            int y = 0;
            int width = region.SourceRegion.Width;
            int height = region.SourceRegion.Height;

            switch (region.HorizontalPlacement)
            {
                case "right":
                    x = frameWidth - width;
                    break;
                case "center":
                    x = (frameWidth - width) / 2;
                    break;
                case "stretch":
                    // Between the left and right regions, which keep their own pixels.
                    x = frame.LeftBorder;
                    width = frameWidth - frame.LeftBorder - frame.RightBorder;
                    break;
            }

            switch (region.VerticalPlacement)
            {
                case "bottom":
                    y = frameHeight - height;
                    break;
                case "center":
                    y = (frameHeight - height) / 2;
                    break;
                case "stretch":
                    y = frame.TopBorder;
                    height = frameHeight - frame.TopBorder - frame.BottomBorder;
                    break;
            }

            return new System.Drawing.Rectangle(x, y, width, height);
        }
    }
}
