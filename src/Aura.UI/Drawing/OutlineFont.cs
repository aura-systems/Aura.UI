// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Cosmos.Kernel.System.Graphics;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Drawing
{
    /// <summary>
    /// A TrueType font laid out in the lines of a bitmap font: its glyphs are drawn at their own
    /// widths with soft edges, and every line keeps the height and the baseline the host gives,
    /// so that a host that moves from a bitmap font to this one keeps its layout.
    /// <para>
    /// Height is the height of a line. Width is the widest advance of a printable character, the
    /// cell of a grid of this font (Aura's components that lay text out in cells, TextBox and
    /// ListBox, take it). The kit's touch components measure their text instead: MeasureString
    /// for a text drawn whole, GetAdvance for one laid out a character at a time.
    /// </para>
    /// <para>
    /// Cosmos kerns a pair of characters only from a font's legacy kern table. GetAdvance leaves
    /// kerning out, and so does a character drawn alone (DrawChar), while MeasureString counts it
    /// as DrawString draws it: a text is measured as it is drawn either way.
    /// </para>
    /// </summary>
    public sealed class OutlineFont : Font
    {
        /// <summary>The characters whose advance and string are kept once known: Latin, Greek and Cyrillic.</summary>
        private const int KeptCharacters = 0x500;

        private readonly int[] _advances = new int[KeptCharacters];
        private readonly string?[] _characters = new string?[KeptCharacters];
        private readonly int _ascent;

        /// <summary>The font drawn.</summary>
        public TrueTypeFont TrueType { get; }

        /// <summary>The size the glyphs are drawn at, in pixels from the font's ascent to its descent.</summary>
        public int SizePx { get; }

        /// <summary>How far below the top of a line its baseline is, in pixels.</summary>
        public int Baseline { get; }

        /// <param name="font">The TrueType font to draw.</param>
        /// <param name="sizePx">The size the glyphs are drawn at.</param>
        /// <param name="lineHeight">The height of a line, 1 to 255 pixels.</param>
        /// <param name="baseline">How far below the top of a line its baseline is.</param>
        public OutlineFont(TrueTypeFont font, int sizePx, int lineHeight, int baseline)
            : base(WidestAdvance(font, sizePx), checked((byte)lineHeight), font.Data)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(lineHeight, 1);
            TrueType = font;
            SizePx = sizePx;
            Baseline = baseline;
            _ascent = font.GetAscent(sizePx);
            Array.Fill(_advances, -1);
        }

        /// <inheritdoc />
        public override int GetLineHeight()
        {
            return Height;
        }

        /// <inheritdoc />
        public override int GetAdvance(char c)
        {
            if (c >= KeptCharacters)
            {
                return TrueType.GetAdvance(c, SizePx);
            }

            int advance = _advances[c];
            if (advance < 0)
            {
                advance = TrueType.GetAdvance(c, SizePx);
                _advances[c] = advance;
            }

            return advance;
        }

        /// <inheritdoc />
        public override int GetMaxAdvance()
        {
            return Width;
        }

        /// <inheritdoc />
        public override int MeasureString(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            return TrueType.MeasureString(text, SizePx);
        }

        /// <summary>The width of a text drawn that many times larger than the font (<see cref="DrawString"/>).</summary>
        public int MeasureString(string text, int scale)
        {
            ArgumentNullException.ThrowIfNull(text);

            return TrueType.MeasureString(text, SizePx * scale);
        }

        /// <summary>
        /// Draws a text, the top of its line at y. A scale draws the glyphs that many times larger,
        /// in a line that many times higher, at the size they have there rather than stretched.
        /// </summary>
        public void DrawString(Canvas canvas, string text, Color color, int x, int y, int scale = 1)
        {
            int size = SizePx * scale;
            int ascent = scale == 1 ? _ascent : TrueType.GetAscent(size);
            canvas.DrawString(text, TrueType, size, color, x, y + (Baseline * scale) - ascent);
        }

        /// <summary>Draws one character, the top of its line at y.</summary>
        public void DrawChar(Canvas canvas, char c, Color color, int x, int y)
        {
            // Cosmos draws a glyph from a string: a character drawn often is made a string once.
            string text;
            if (c < KeptCharacters)
            {
                text = _characters[c] ??= c.ToString();
            }
            else
            {
                text = c.ToString();
            }

            canvas.DrawString(text, TrueType, SizePx, color, x, y + Baseline - _ascent);
        }

        /// <summary>The widest advance of a printable ASCII character at that size: the cell of a grid of the font.</summary>
        private static byte WidestAdvance(TrueTypeFont font, int sizePx)
        {
            ArgumentNullException.ThrowIfNull(font);

            int widest = 1;
            for (char c = '!'; c <= '~'; c++)
            {
                widest = Math.Max(widest, font.GetAdvance(c, sizePx));
            }

            return (byte)Math.Min(widest, byte.MaxValue);
        }
    }
}
