// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A text of a screen: on one line, cut with an ellipsis where the screen ends, or on as many
    /// as it takes when it wraps. A line break of the text starts a line.
    /// <para>
    /// On a phone it is as large as its text, which starts at its left. In a column its lines are
    /// in the middle, a text that does not wrap has a second line, since what ends it is often what
    /// it is about (the folder shown, at the end of its path), and one that says less is smaller.
    /// </para>
    /// </summary>
    public sealed class TouchLabel : TouchComponent
    {
        /// <summary>The most lines a text that wraps takes unless it is told otherwise, and the most a dialog's does on a phone.</summary>
        private const int UsualLines = 12;
        private const int MessageLines = 10;

        /// <summary>The most lines a text that does not wrap takes in a column.</summary>
        private const int UnwrappedLines = 2;

        /// <summary>In a column a text is no wider than this, less than a row: its lines sit away from the round edge.</summary>
        private const int MaxColumnWidth = 312;

        private readonly List<FittedText> _lines = [];
        private readonly LabelKind _kind;
        private readonly Font _font;
        private readonly bool _wraps;

        /// <summary>How wide a line can be, for a label on its own: 0 for one that something holds, which measures it.</summary>
        private readonly int _room;

        private string _text;
        private int _maxLines;

        /// <summary>What the label says. One on its own takes the size of its text.</summary>
        public string Text
        {
            get => _text;
            set
            {
                if (value != _text)
                {
                    _text = value;
                    TakeSize();
                    MarkDirty();
                }
            }
        }

        /// <summary>The most lines a text that wraps takes: what is past them is left out.</summary>
        public int MaxLines
        {
            get => _maxLines;
            set
            {
                if (value != _maxLines)
                {
                    _maxLines = value;
                    TakeSize();
                    MarkDirty();
                }
            }
        }

        public override int PreferredWidth => _room == 0 ? -1 : WidestLine();

        public override int PreferredHeight => _room == 0 ? -1 : Math.Max(1, _lines.Count) * _font.Height;

        /// <param name="wraps">Whether a text longer than a line goes on several.</param>
        /// <param name="room">How wide a line can be, for a label on its own on a phone's screen. 0 for one that something holds.</param>
        public TouchLabel(string text, LabelKind kind = LabelKind.Body, bool wraps = false, int room = 0) : base(0, 0, 0, 0)
        {
            _text = text;
            _kind = kind;
            _wraps = wraps;
            _maxLines = kind == LabelKind.Message && !Style.IsColumn ? MessageLines : UsualLines;
            _room = Style.IsColumn ? 0 : room;
            _font = kind == LabelKind.Large ? Style.Large : kind == LabelKind.Body ? Style.Body : Style.Small;
            TakeSize();
        }

        public override void Measure(int width)
        {
            _lines.Clear();
            if (_text.Length > 0)
            {
                Cut(width);
            }

            MeasuredHeight = _lines.Count * _font.Height;
        }

        public override void Paint(Painter painter, int top)
        {
            bool column = Style.IsColumn;
            bool dim = _kind == LabelKind.Dim || (_kind == LabelKind.Message && !column);
            Color color = dim && !painter.IsLit ? TouchSkin.DimTextColor : TouchSkin.TextColor;
            for (int i = 0; i < _lines.Count; i++)
            {
                int y = top + (i * _font.Height);
                if (y + _font.Height <= 0 || y >= painter.Height)
                {
                    continue;
                }

                FittedText line = _lines[i];
                int room = _room > 0 ? _room : painter.WidthAt(y, _font.Height);
                if (column)
                {
                    room = _kind == LabelKind.Large ? painter.MaxWidth : Math.Min(room, MaxColumnWidth);
                }

                int left = column ? painter.CenterX - (line.WidthFor(room) / 2) : painter.CenterX - (painter.MaxWidth / 2);
                painter.DrawText(line.For(room), _font, color, left, y);
            }
        }

        /// <summary>Puts the text on lines.</summary>
        private void Cut(int width)
        {
            bool column = Style.IsColumn;
            if (_kind == LabelKind.Large)
            {
                _lines.Add(new FittedText(_text, _font));
                return;
            }

            if (!column && !_wraps)
            {
                foreach (string line in _text.Split('\n'))
                {
                    _lines.Add(new FittedText(line, _font));
                }

                return;
            }

            int room = column ? Math.Min(width, MaxColumnWidth) : width;
            int most = !_wraps && !_text.Contains('\n') ? UnwrappedLines : _maxLines;
            foreach (string line in TextLines.Wrap(_text, _font, room, most))
            {
                _lines.Add(new FittedText(line, _font));
            }
        }

        /// <summary>Gives a label on its own the size of its text.</summary>
        private void TakeSize()
        {
            if (_room == 0)
            {
                return;
            }

            Measure(_room);
            if (PreferredWidth != Width || PreferredHeight != Height)
            {
                SetSize(PreferredWidth, PreferredHeight);
            }
        }

        private int WidestLine()
        {
            int widest = 0;
            for (int i = 0; i < _lines.Count; i++)
            {
                widest = Math.Max(widest, _lines[i].WidthFor(_room));
            }

            return widest;
        }
    }
}
