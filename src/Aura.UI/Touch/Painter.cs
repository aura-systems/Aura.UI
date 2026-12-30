// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Drawing;
using Aura.UI.Skins;
using Cosmos.Kernel.System.Graphics;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// What a touch component is painted with: a canvas, where the middle of what is painted is
    /// across it, and how wide a row can be at a height of it. On a flat screen a row is as wide as
    /// the component. On a round panel it is as wide as the circle leaves room for where it sits:
    /// the widest in the middle, narrower towards the top and the bottom.
    /// </summary>
    public sealed class Painter
    {
        /// <summary>The space kept between a row and the edge of a round panel.</summary>
        private const int EdgeInset = 12;

        /// <summary>The space kept on each side of the widest row of a round panel.</summary>
        private const int SideMargin = 24;

        /// <summary>A row near the top or the bottom of a round panel is never narrower than this: the panel's edge cuts it.</summary>
        private const int MinWidth = 140;

        private readonly bool _round;

        public Canvas Canvas { get; }

        /// <summary>The height of the canvas: nothing past it is seen.</summary>
        public int Height => Canvas.Height;

        /// <summary>The widest a row gets.</summary>
        public int MaxWidth { get; }

        /// <summary>
        /// Where the middle of what is painted is, across the canvas: the canvas's own, but while a
        /// finger pulls a screen aside to leave it.
        /// </summary>
        public int CenterX { get; set; }

        /// <summary>The background is the accent, for what rings: a text on it has the color of text, whatever it says.</summary>
        public bool IsLit { get; set; }

        private Painter(Canvas canvas, int maxWidth, bool round)
        {
            _round = round;
            Canvas = canvas;
            MaxWidth = maxWidth;
            CenterX = canvas.Width / 2;
        }

        /// <summary>For a component on its own canvas.</summary>
        /// <param name="width">How wide a row is, in the middle of the canvas.</param>
        public static Painter Flat(Canvas canvas, int width)
        {
            return new Painter(canvas, width, false);
        }

        /// <summary>For the square canvas of a round panel.</summary>
        public static Painter Round(Canvas canvas)
        {
            return new Painter(canvas, canvas.Width - (SideMargin * 2), true);
        }

        /// <summary>How wide a row of that height is when its top is there on the canvas.</summary>
        public int WidthAt(int top, int height)
        {
            if (!_round)
            {
                return MaxWidth;
            }

            // Between the row's middle and its far edge: its round corners then stay in the circle.
            int radius = Canvas.Width / 2;
            int distance = Math.Abs(top + (height / 2) - radius) + (height / 4);
            if (distance >= radius)
            {
                return MinWidth;
            }

            int half = (int)MathF.Sqrt((radius * radius) - (distance * distance)) - EdgeInset;
            return Math.Clamp(half * 2, MinWidth, MaxWidth);
        }

        /// <summary>Draws a text, the top of its line at y.</summary>
        public void DrawText(string text, Font font, Color color, int x, int y)
        {
            if (text.Length > 0)
            {
                TextDrawing.DrawString(Canvas, text, font, color, x, y);
            }
        }

        /// <summary>Draws a frame of a skin over that rectangle. Nothing for no frame.</summary>
        public void DrawFrame(Frame? frame, int x, int y, int width, int height)
        {
            FrameDrawing.Draw(Canvas, frame, x, y, width, height);
        }

        /// <summary>Draws a frame that is one picture, at its own size, in the middle of that rectangle.</summary>
        /// <param name="opacity">255 as the skin has it, less for what cannot be used now.</param>
        public void DrawPicture(Frame frame, int x, int y, int width, int height, byte opacity = 255)
        {
            FrameDrawing.DrawPicture(Canvas, frame, x + ((width - frame.PictureWidth) / 2), y + ((height - frame.PictureHeight) / 2), opacity);
        }

        /// <summary>Fills a rectangle with round corners.</summary>
        public void FillRounded(int x, int y, int width, int height, int radius, Color color)
        {
            SoftShapes.FillRounded(Canvas, x, y, width, height, radius, color);
        }
    }
}
