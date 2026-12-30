// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A line of text that is cut to the width it is given, which on a round panel changes as its
    /// row moves: the cut is made again only when the width or the text did change.
    /// </summary>
    public sealed class FittedText
    {
        private readonly Font _font;

        private string _text;
        private int _fullWidth = -1;

        /// <summary>The width the text was last cut to, with what it gave and how wide that is.</summary>
        private int _room = -1;
        private string _fitted = string.Empty;
        private int _fittedWidth;

        /// <summary>The whole text.</summary>
        public string Text
        {
            get => _text;
            set
            {
                if (value != _text)
                {
                    _text = value;
                    _fullWidth = -1;
                    _room = -1;
                }
            }
        }

        /// <summary>The width of the whole text.</summary>
        public int FullWidth
        {
            get
            {
                if (_fullWidth < 0)
                {
                    _fullWidth = _font.MeasureString(_text);
                }

                return _fullWidth;
            }
        }

        public FittedText(string text, Font font)
        {
            _text = text;
            _font = font;
        }

        /// <summary>The text as it fits in that width.</summary>
        public string For(int room)
        {
            if (FullWidth <= room)
            {
                return _text;
            }

            Cut(room);
            return _fitted;
        }

        /// <summary>How wide the text is once it fits in that width.</summary>
        public int WidthFor(int room)
        {
            if (FullWidth <= room)
            {
                return FullWidth;
            }

            Cut(room);
            return _fittedWidth;
        }

        private void Cut(int room)
        {
            if (room != _room)
            {
                _room = room;
                _fitted = TextLines.Fit(_text, _font, room);
                _fittedWidth = _font.MeasureString(_fitted);
            }
        }
    }
}
