/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Label class
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using System.Drawing;
using Aura.UI.Components;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Desktop
{
    public class Label : Component
    {
        public Color TextColor;

        private string _text;

        // The text cut at its '\n's, and the width of its longest line.
        private string[] _lines;
        private int _textWidth;

        public Label(string text, Color color, int x, int y) : base(x, y, TextWidth(text), LineCount(text) * Gui.Font.Height)
        {
            TextColor = color;
            SetText(text);
        }

        /// <summary>
        /// The label resizes to its text, and redraws only when the text changes. A '\n' starts a
        /// new line.
        /// </summary>
        public string Text
        {
            get
            {
                return _text;
            }
            set
            {
                value = value ?? "";

                if (value == _text)
                {
                    return;
                }

                SetText(value);

                if (PreferredWidth != Width || PreferredHeight != Height)
                {
                    SetSize(PreferredWidth, PreferredHeight);
                }

                MarkDirty();
            }
        }

        /// <summary>
        /// The text's size in Gui.Font: its longest line by its number of lines.
        /// </summary>
        public override int PreferredWidth => _textWidth;
        public override int PreferredHeight => _lines.Length * Gui.Font.Height;

        public override void Draw()
        {
            Clear(Color.Transparent);

            for (int i = 0; i < _lines.Length; i++)
            {
                if (_lines[i] != "")
                {
                    DrawString(_lines[i], Gui.Font, TextColor, 0, i * Gui.Font.Height);
                }
            }
        }

        private void SetText(string text)
        {
            _text = text ?? "";
            _lines = _text.Split('\n');
            _textWidth = TextWidth(_text);
        }

        private static int LineCount(string text)
        {
            return string.IsNullOrEmpty(text) ? 1 : text.Split('\n').Length;
        }

        private static int TextWidth(string text)
        {
            int width = 0;

            if (text != null)
            {
                foreach (string line in text.Split('\n'))
                {
                    width = Math.Max(width, Gui.Font.MeasureString(line));
                }
            }

            return width;
        }
    }
}
