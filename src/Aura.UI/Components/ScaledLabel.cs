// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Drawing;
using Aura.UI.Drawing;

namespace Aura.UI.Components
{
    /// <summary>
    /// One line of text drawn Scale times larger than the font, for a clock or a screen's title:
    /// an <see cref="OutlineFont"/> at that size, a bitmap font with each of its pixels made a
    /// square of Scale pixels.
    /// </summary>
    public sealed class ScaledLabel : Component
    {
        private readonly int _scale;
        private readonly Color _color;
        private string _text;

        /// <summary>The label takes the size of its text.</summary>
        public string Text
        {
            get => _text;
            set
            {
                if (value == _text)
                {
                    return;
                }

                _text = value;
                if (PreferredWidth != Width)
                {
                    SetSize(PreferredWidth, PreferredHeight);
                }

                MarkDirty();
            }
        }

        public override int PreferredWidth => TextDrawing.MeasureString(Gui.Font, _text, _scale);

        public override int PreferredHeight => Gui.Font.Height * _scale;

        public ScaledLabel(string text, Color color, int scale, int x, int y)
            : base(x, y, TextDrawing.MeasureString(Gui.Font, text, scale), Gui.Font.Height * scale)
        {
            _text = text;
            _color = color;
            _scale = scale;
        }

        /// <summary>The text looks the same under the pointer.</summary>
        public override void Update()
        {
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            if (_text.Length == 0)
            {
                return;
            }

            TextDrawing.DrawString(GetBuffer(), _text, Gui.Font, _color, 0, 0, _scale);
        }
    }
}
