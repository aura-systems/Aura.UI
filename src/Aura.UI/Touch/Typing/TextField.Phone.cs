// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Skins;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>The field on a phone: the skin's frame, the caret, and the text selected.</summary>
    public sealed partial class TextField
    {
        private const int PhoneHeight = 72;
        private const int Padding = 20;

        /// <summary>How far the selection reaches beyond the text, above, below and on each side.</summary>
        private const int SelectionMargin = 4;

        private void PaintOnPhone(Painter painter, int top)
        {
            int width = painter.WidthAt(top, Height);
            int x = painter.CenterX - (width / 2);
            painter.DrawFrame(Theme.GetFrame(_editing ? "input.normal" : "input.idle"), x, top, width, Height);

            Font font = Style.Body;
            int textY = top + ((Height - font.Height) / 2);
            int textX = x + Padding;
            int room = width - (Padding * 2) - CaretGap - CaretWidth;
            Frame caret = Theme.GetFrame("cursor.caret");
            if (_text.Length == 0)
            {
                // The mark where the next character goes, then the hint, as much of it as the
                // field has room for.
                int hintX = textX;
                if (_editing)
                {
                    painter.DrawFrame(caret, textX + CaretGap, textY, CaretWidth, font.Height);
                    hintX += (CaretGap * 2) + CaretWidth;
                }

                painter.DrawText(_hint.Substring(0, Fit(_hint, room, font)), font, Theme.Colors.DimText, hintX, textY);
                return;
            }

            // While the field edits, the end of the text, as many characters as the field has
            // room for before the mark; at rest, its start.
            string shown;
            if (_editing)
            {
                int used = 0;
                int first = _text.Length;
                while (first > 0 && used + font.GetAdvance(_text[first - 1]) <= room)
                {
                    first--;
                    used += font.GetAdvance(_text[first]);
                }

                shown = _text.Substring(first);
            }
            else
            {
                shown = _text.Substring(0, Fit(_text, room, font));
            }

            int shownWidth = font.MeasureString(shown);
            if (_selected)
            {
                painter.DrawFrame(Theme.GetFrame("input.selection"), textX - SelectionMargin, textY - SelectionMargin, shownWidth + (SelectionMargin * 2), font.Height + (SelectionMargin * 2));
            }

            painter.DrawText(shown, font, Theme.Colors.Text, textX, textY);
            if (_editing && !_selected)
            {
                painter.DrawFrame(caret, textX + shownWidth + CaretGap, textY, CaretWidth, font.Height);
            }
        }

        /// <summary>How many of a text's first characters fit in the room.</summary>
        private static int Fit(string text, int room, Font font)
        {
            int used = 0;
            int count = 0;
            while (count < text.Length && used + font.GetAdvance(text[count]) <= room)
            {
                used += font.GetAdvance(text[count]);
                count++;
            }

            return count;
        }
    }
}
