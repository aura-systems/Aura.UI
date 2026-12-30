// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Drawing;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>The text on a phone: its lines in a frame, cut to its width, and the caret in them.</summary>
    public sealed partial class TextArea
    {
        private void PaintOnPhone(Painter painter)
        {
            painter.DrawFrame(Theme.GetFrame("list"), 0, 0, Width, Height);

            // The characters are drawn one by one where Advance puts them, which is where the
            // caret and a tap find them.
            Font font = Style.Body;
            int lineHeight = LineHeight;
            int right = Width - Padding;
            int first = Math.Max(0, (Offset - Padding) / lineHeight);
            for (int line = first; line < _starts.Count; line++)
            {
                int y = Padding + (line * lineHeight) - Offset;
                if (y >= Height)
                {
                    break;
                }

                int x = Padding;
                for (int i = _starts[line]; i < _ends[line] && x < right; i++)
                {
                    char c = _text[i];
                    if (c > ' ')
                    {
                        TextDrawing.DrawChar(painter.Canvas, c, font, Theme.Colors.Text, x, y);
                    }

                    x += Advance(font, c);
                }
            }

            if (_editing)
            {
                int line = LineOf(_caretIndex);
                int x = Math.Min(Padding + XOf(line, _caretIndex), right);
                int y = Padding + (line * lineHeight) - Offset;
                if (y + font.Height > 0 && y < Height)
                {
                    painter.DrawFrame(Theme.GetFrame("cursor.caret"), x - 1, y, CaretWidth, font.Height);
                }
            }

            PaintThumb(painter);
        }

        /// <summary>Moves the caret that many lines down, or up when negative, keeping to where it was across.</summary>
        private void MoveLines(int count)
        {
            int line = LineOf(_caretIndex);
            if (_goalX < 0)
            {
                _goalX = XOf(line, _caretIndex);
            }

            int target = Math.Clamp(line + count, 0, _starts.Count - 1);
            _caretIndex = IndexAt(target, _goalX);
        }

        /// <summary>
        /// The last place of a line the caret can be at: before its line break, or before the
        /// space a line cut at a space ends with, which the next line starts after.
        /// </summary>
        private int LineEnd(int line)
        {
            int end = _ends[line];
            bool cut = line < _starts.Count - 1 && end == _starts[line + 1];
            return cut && end > _starts[line] ? end - 1 : end;
        }

        /// <summary>Puts the caret between the two characters nearest to a point of the panel.</summary>
        private void PlaceCaret(int panelX, int panelY)
        {
            int line = Math.Clamp((panelY - AbsoluteY - Padding + Offset) / LineHeight, 0, _starts.Count - 1);
            _caretIndex = IndexAt(line, panelX - AbsoluteX - Padding);
            _goalX = -1;
        }

        /// <summary>How far from the left of the lines a place of a line is, in pixels.</summary>
        private int XOf(int line, int index)
        {
            Font font = Style.Body;
            int x = 0;
            for (int i = _starts[line]; i < index; i++)
            {
                x += Advance(font, _text[i]);
            }

            return x;
        }

        /// <summary>The place of a line nearest to a distance from the left of the lines: before a character up to its middle, after it past.</summary>
        private int IndexAt(int line, int x)
        {
            Font font = Style.Body;
            int end = LineEnd(line);
            int left = 0;
            for (int i = _starts[line]; i < end; i++)
            {
                int advance = Advance(font, _text[i]);
                if (x < left + (advance / 2))
                {
                    return i;
                }

                left += advance;
            }

            return end;
        }

        /// <summary>
        /// How far a character moves the next one. A control character (a tab of a file) is as
        /// wide as a space, which it is drawn as.
        /// </summary>
        private static int Advance(Font font, char c)
        {
            return font.GetAdvance(c < ' ' ? ' ' : c);
        }

        /// <summary>Scrolls no further than it takes to show the caret's line whole.</summary>
        private void ShowCaret()
        {
            int top = Padding + (LineOf(_caretIndex) * LineHeight);
            if (top - Padding < Offset)
            {
                JumpTo(top - Padding);
            }
            else if (top + LineHeight + Padding > Offset + Height)
            {
                JumpTo(top + LineHeight + Padding - Height);
            }
        }

        /// <summary>
        /// The line a place of the text is on: the last line that starts at it or before. A place
        /// where a line was cut at a space is the start of the next line.
        /// </summary>
        private int LineOf(int index)
        {
            int low = 0;
            int high = _starts.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (_starts[middle] <= index)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return low;
        }

        /// <summary>
        /// Cuts the text into the lines the area is wide enough for. A line ends at a line break,
        /// or after the last space that leaves it no wider than the area, and a word longer than
        /// a line is cut. A text that ends with a line break ends with an empty line, where the
        /// caret can go.
        /// </summary>
        private void Wrap()
        {
            _starts.Clear();
            _ends.Clear();

            Font font = Style.Body;
            int room = Math.Max(1, Width - (Padding * 2) - CaretWidth);
            string text = _text;
            int start = 0;
            while (true)
            {
                // The characters the line has room for, one at least. The spaces a line ends
                // with are its own, past its edge when they have to be: a line break right after
                // a full line still ends that line.
                int end = start;
                int used = 0;
                int space = -1;
                while (end < text.Length && text[end] != '\n')
                {
                    char c = text[end];
                    int advance = Advance(font, c);
                    if (c == ' ')
                    {
                        space = end;
                    }
                    else if (used + advance > room && end > start)
                    {
                        break;
                    }

                    used += advance;
                    end++;
                }

                if (end == text.Length)
                {
                    AddLine(start, end);
                    return;
                }

                if (text[end] == '\n')
                {
                    AddLine(start, end);
                    start = end + 1;
                    continue;
                }

                // Cut after the line's last space, or inside a word longer than a line.
                int cut = space >= start ? space + 1 : end;
                AddLine(start, cut);
                start = cut;
            }
        }

        private void AddLine(int start, int end)
        {
            _starts.Add(start);
            _ends.Add(end);
        }
    }
}
