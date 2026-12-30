/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Text box: the cursor and the selection
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// Where the cursor is in the text, and what is selected: from the anchor to the cursor.
    /// </summary>
    public partial class TextBox
    {
        // On several lines the cursor is _cursorPosition in line _linePosition, else an index in the text.
        private int _cursorPosition = 0;

        private int _linePosition = 0;

        // The column Up and Down aim for, kept through shorter lines; -1 outside vertical moves.
        private int _preferredColumn = -1;

        // The selection runs from the anchor to the cursor (line and column, as the cursor's); nothing
        // is selected when they are the same place.
        private int _anchorLine = 0;

        private int _anchorPosition = 0;
        private bool HasSelection => _anchorLine != _linePosition || _anchorPosition != _cursorPosition;

        /// <summary>
        /// The selected text, "" for none.
        /// </summary>
        public string SelectedText
        {
            get
            {
                int start, end;
                GetSelection(out start, out end);
                return _text.Substring(start, end - start);
            }
        }

        private int CursorIndex => IndexOf(_linePosition, _cursorPosition);

        /// <summary>
        /// The selection's start and end, lines and columns in the text's order (the same place when
        /// nothing is selected).
        /// </summary>
        private void GetSelection(out int startLine, out int startColumn, out int endLine, out int endColumn)
        {
            int cursorLine = _linePosition;
            int cursorColumn = _cursorPosition;
            int anchorLine = _anchorLine;
            int anchorColumn = _anchorPosition;

            ClampPosition(ref cursorLine, ref cursorColumn);
            ClampPosition(ref anchorLine, ref anchorColumn);

            bool anchorFirst = anchorLine < cursorLine || (anchorLine == cursorLine && anchorColumn <= cursorColumn);

            startLine = anchorFirst ? anchorLine : cursorLine;
            startColumn = anchorFirst ? anchorColumn : cursorColumn;
            endLine = anchorFirst ? cursorLine : anchorLine;
            endColumn = anchorFirst ? cursorColumn : anchorColumn;
        }

        /// <summary>
        /// The selection's start and end as indexes in Text.
        /// </summary>
        private void GetSelection(out int start, out int end)
        {
            int startLine, startColumn, endLine, endColumn;
            GetSelection(out startLine, out startColumn, out endLine, out endColumn);

            start = IndexOf(startLine, startColumn);
            end = IndexOf(endLine, endColumn);
        }

        /// <summary>
        /// The index in Text of a line and column.
        /// </summary>
        private int IndexOf(int line, int column)
        {
            int index = column;

            if (Multiline)
            {
                string[] lines = Lines;

                for (int i = 0; i < line && i < lines.Length; i++)
                {
                    index += lines[i].Length + 1;
                }
            }

            return index;
        }

        /// <summary>
        /// Keeps the cursor and the selection's start in the text, which the app may have changed.
        /// </summary>
        private void ClampCursor()
        {
            ClampPosition(ref _linePosition, ref _cursorPosition);
            ClampPosition(ref _anchorLine, ref _anchorPosition);
        }

        private void ClampPosition(ref int line, ref int column)
        {
            if (Multiline)
            {
                line = Math.Max(0, Math.Min(line, Lines.Length - 1));
                column = Math.Max(0, Math.Min(column, Lines[line].Length));
            }
            else
            {
                line = 0;
                column = Math.Max(0, Math.Min(column, _text.Length));
            }
        }

        /// <summary>
        /// Puts the cursor there. The selection goes, unless extend (Shift held) keeps its start.
        /// </summary>
        private void MoveCursor(int line, int column, bool extend)
        {
            _linePosition = line;
            _cursorPosition = column;

            if (!extend)
            {
                CollapseSelection();
            }

            _cursorVisible = true;
            MarkDirty();
        }

        /// <summary>
        /// Puts the cursor at that index in Text, as MoveCursor.
        /// </summary>
        private void MoveToIndex(int index, bool extend)
        {
            int line = 0;

            if (Multiline)
            {
                string[] lines = Lines;

                while (line < lines.Length - 1 && index > lines[line].Length)
                {
                    index -= lines[line].Length + 1;
                    line++;
                }

                index = Math.Min(index, lines[line].Length);
            }
            else
            {
                index = Math.Min(index, _text.Length);
            }

            MoveCursor(line, Math.Max(0, index), extend);
        }

        /// <summary>
        /// Moves the cursor to that line, at the column the vertical moves started from, or at the
        /// line's end when the line is shorter.
        /// </summary>
        private void MoveToLine(int line, bool extend)
        {
            if (_preferredColumn < 0)
            {
                _preferredColumn = _cursorPosition;
            }

            MoveCursor(line, Math.Min(_preferredColumn, Lines[line].Length), extend);
        }

        private void CollapseSelection()
        {
            _anchorLine = _linePosition;
            _anchorPosition = _cursorPosition;
        }

        private void SelectAll()
        {
            _anchorLine = 0;
            _anchorPosition = 0;
            MoveToIndex(_text.Length, true);
            ScrollToCursor();
        }

        /// <summary>
        /// Puts that text in place of the selection, or at the cursor; the cursor goes after it.
        /// </summary>
        private void ReplaceSelection(string text)
        {
            int start, end;
            GetSelection(out start, out end);

            Text = _text.Substring(0, start) + text + _text.Substring(end);
            MoveToIndex(start + text.Length, false);
            _preferredColumn = -1;

            // From the menu too, not only a key: the view follows the cursor.
            ScrollToCursor();
        }
    }
}
