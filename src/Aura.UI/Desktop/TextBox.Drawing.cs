/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Text box: its picture
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The text box as it is drawn: its lines, the selection, the cursor and the bars.
    /// </summary>
    public partial class TextBox
    {
        public override void Draw()
        {
            base.Draw();

            if (Multiline)
            {
                DrawLines();
            }
            else
            {
                string visibleText = Text.Length > _scrollOffset ? Text.Substring(_scrollOffset) : "";
                int maxVisibleLength = Width / Gui.Font.Width;
                if (visibleText.Length > maxVisibleLength)
                {
                    visibleText = visibleText.Substring(0, maxVisibleLength);
                }

                // The selected characters in view.
                int from = 0;
                int to = 0;

                if (_isSelected)
                {
                    GetSelection(out from, out to);
                    from = Math.Max(0, from - _scrollOffset);
                    to = Math.Min(visibleText.Length, to - _scrollOffset);
                }

                if (Password)
                {
                    if (from < to)
                    {
                        DrawFilledRectangle(DesktopColors.Selection, 2 + from * 8, TextPadding, (to - from) * 8, Gui.Font.Height);
                    }

                    int px = 0 + 6;
                    for (int i = 0; i < visibleText.Length; i++)
                    {
                        DrawFilledCircle(i >= from && i < to ? DesktopColors.White : DesktopColors.Black, px, Height / 2 - 3 / 2, 3);
                        px += 6 + 2;
                    }
                }
                else
                {
                    DrawString(visibleText, Gui.Font, DesktopColors.Black, 0 + 4, 0 + 4);
                    DrawSelection(visibleText, from, to, TextPadding);

                    if (_isSelected && _cursorVisible)
                    {
                        int cursorX = ((_cursorPosition - _scrollOffset) * Gui.Font.Width) + 4;
                        DrawFilledRectangle(DesktopColors.Black, cursorX, 0 + 4, 2, Gui.Font.Height);
                    }
                }
            }
        }

        /// <summary>
        /// The lines in view (whole lines only), the cursor, and the scroll bars the text needs.
        /// </summary>
        private void DrawLines()
        {
            string[] lines = Lines;
            int columns = VisibleColumns;
            int textHeight = TextAreaHeight;

            // The text may have changed under the view.
            _scrollX = Math.Max(0, Math.Min(_scrollX, MaxScrollX));
            _scrollY = Math.Max(0, Math.Min(_scrollY, MaxScrollY));

            int startLine, startColumn, endLine, endColumn;
            GetSelection(out startLine, out startColumn, out endLine, out endColumn);
            bool hasSelection = startLine != endLine || startColumn != endColumn;

            for (int row = 0; _scrollY + row < lines.Length; row++)
            {
                int y = TextPadding + row * Gui.Font.Height;

                if (y + Gui.Font.Height > textHeight)
                {
                    break;
                }

                int index = _scrollY + row;
                string line = lines[index];
                string visible = line.Length > _scrollX ? line.Substring(_scrollX, Math.Min(columns, line.Length - _scrollX)) : "";

                DrawString(visible, Gui.Font, DesktopColors.Black, TextPadding, y);

                // A selected line break takes a column after the line.
                if (_isSelected && hasSelection && index >= startLine && index <= endLine)
                {
                    int from = index == startLine ? startColumn : 0;
                    int to = index == endLine ? endColumn : line.Length + 1;

                    DrawSelection(visible, Math.Max(0, from - _scrollX), Math.Min(columns, to - _scrollX), y);
                }

                if (_isSelected && _cursorVisible && index == _linePosition)
                {
                    int column = _cursorPosition - _scrollX;

                    if (column >= 0 && column < columns)
                    {
                        DrawFilledRectangle(DesktopColors.Black, TextPadding + column * Gui.Font.Width, y, 2, Gui.Font.Height);
                    }
                }
            }

            bool horizontal, vertical;
            GetScrollBars(out horizontal, out vertical);

            if (horizontal)
            {
                _drawnHorizontalThumb = GetHorizontalThumbFrame();

                DrawFrame(_horizontalRail, HorizontalBarX, HorizontalBarY, HorizontalBarWidth, ScrollBarSize);
                DrawFrame(_drawnHorizontalThumb, HorizontalThumbX, HorizontalBarY, HorizontalThumbWidth, ScrollBarSize);
            }

            if (vertical)
            {
                _drawnVerticalThumb = GetVerticalThumbFrame();

                DrawFrame(_verticalRail, VerticalBarX, VerticalBarY, ScrollBarSize, VerticalBarHeight);
                DrawFrame(_drawnVerticalThumb, VerticalBarX, VerticalThumbY, ScrollBarSize, VerticalThumbHeight);
            }
        }

        /// <summary>
        /// Draws the columns from..to (0 the first in view) of a line drawn at y on the selection
        /// color, their characters in white.
        /// </summary>
        private void DrawSelection(string visible, int from, int to, int y)
        {
            if (from >= to)
            {
                return;
            }

            DrawFilledRectangle(DesktopColors.Selection, TextPadding + from * Gui.Font.Width, y, (to - from) * Gui.Font.Width, Gui.Font.Height);

            int textTo = Math.Min(to, visible.Length);

            if (from < textTo)
            {
                DrawString(visible.Substring(from, textTo - from), Gui.Font, DesktopColors.White, TextPadding + from * Gui.Font.Width, y);
            }
        }
    }
}
