// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Cosmos.Kernel.System.Graphics;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Drawing
{
    /// <summary>
    /// Draws text on a canvas in any font, the top of its line at the y given: an
    /// <see cref="OutlineFont"/> in its lines, any other font as Cosmos draws it. Components draw
    /// through it (Component.DrawString); a host that draws text on a canvas of its own does too.
    /// </summary>
    public static class TextDrawing
    {
        /// <summary>Draws a text.</summary>
        public static void DrawString(Canvas canvas, string text, Font font, Color color, int x, int y)
        {
            if (font is OutlineFont outline)
            {
                outline.DrawString(canvas, text, color, x, y);
            }
            else
            {
                canvas.DrawString(text, font, color, x, y);
            }
        }

        /// <summary>
        /// Draws a text that many times larger than the font, in a line that many times higher: an
        /// outline font at that size, a bitmap font with each of its pixels made a square.
        /// </summary>
        public static void DrawString(Canvas canvas, string text, Font font, Color color, int x, int y, int scale)
        {
            if (font is OutlineFont outline)
            {
                outline.DrawString(canvas, text, color, x, y, scale);
                return;
            }

            if (scale == 1)
            {
                canvas.DrawString(text, font, color, x, y);
                return;
            }

            Canvas glyphs = new(font.MeasureString(text), font.Height);
            glyphs.Clear(Color.Transparent);
            glyphs.DrawString(text, font, color, 0, 0);
            canvas.DrawCanvas(glyphs, x, y, glyphs.Width * scale, glyphs.Height * scale);
        }

        /// <summary>Draws one character.</summary>
        public static void DrawChar(Canvas canvas, char c, Font font, Color color, int x, int y)
        {
            if (font is OutlineFont outline)
            {
                outline.DrawChar(canvas, c, color, x, y);
            }
            else
            {
                canvas.DrawChar(c, font, color, x, y);
            }
        }

        /// <summary>The width of a text drawn that many times larger than the font (<see cref="DrawString(Canvas, string, Font, Color, int, int, int)"/>).</summary>
        public static int MeasureString(Font font, string text, int scale)
        {
            return font is OutlineFont outline ? outline.MeasureString(text, scale) : font.MeasureString(text) * scale;
        }
    }
}
