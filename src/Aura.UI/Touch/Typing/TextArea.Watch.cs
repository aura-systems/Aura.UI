// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>The text on a watch, which has no keyboard: it is read, and not written.</summary>
    public sealed partial class TextArea
    {
        /// <summary>The most lines that are shown, and the widest one is: it sits away from the round edge.</summary>
        private const int MaxWatchLines = 2000;
        private const int MaxWatchWidth = 312;

        /// <summary>The lines as they are shown, and the width they were cut for: 0 once the text changed.</summary>
        private readonly List<FittedText> _watchLines = [];
        private int _watchWidth;

        /// <summary>Puts the text on the lines a watch shows, once for a text and a width.</summary>
        /// <returns>The height they take.</returns>
        private int MeasureOnWatch(int width)
        {
            int lineWidth = Math.Min(width, MaxWatchWidth);
            if (lineWidth != _watchWidth)
            {
                _watchWidth = lineWidth;
                _watchLines.Clear();
                foreach (string line in TextLines.Wrap(_text.Length == 0 ? Style.NoTextNote : _text, Style.Small, lineWidth, MaxWatchLines))
                {
                    _watchLines.Add(new FittedText(line, Style.Small));
                }
            }

            return _watchLines.Count * Style.Small.Height;
        }

        private void PaintOnWatch(Painter painter, int top)
        {
            Font font = Style.Small;
            for (int i = Math.Max(0, -top / font.Height); i < _watchLines.Count; i++)
            {
                int y = top + (i * font.Height);
                if (y >= painter.Height)
                {
                    break;
                }

                int room = Math.Min(painter.WidthAt(y, font.Height), MaxWatchWidth);
                painter.DrawText(_watchLines[i].For(room), font, _text.Length == 0 ? Theme.Colors.DimText : Theme.Colors.Text, painter.CenterX - (room / 2), y);
            }
        }
    }
}
