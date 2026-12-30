// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Skin;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The buttons of a dialog, at its end: one that leaves it, and beside it the one that goes on,
    /// in the accent, with the word it is given. A dialog that only tells has the first alone. In a
    /// column the first is round, with a cross in place of its word, when there are two.
    /// </summary>
    internal sealed class DialogButtons : TouchComponent
    {
        /// <summary>The item that leaves the dialog, and the one that goes on.</summary>
        public const int Cancel = 0;
        public const int Accept = 1;

        private const int ScreenGap = 16;
        private const int ColumnGap = 12;
        private const int ColumnPadding = 28;
        private const int MinColumnWidth = 132;

        private readonly FittedText _cancelText;
        private readonly FittedText? _acceptText;
        private readonly Action _cancel;
        private readonly Action _accept;

        internal override int GapAbove => 20;

        /// <param name="cancelText">What the button that leaves the dialog says.</param>
        /// <param name="acceptText">What the button that goes on says, null for a dialog that only tells.</param>
        public DialogButtons(string cancelText, string? acceptText, Action cancel, Action accept) : base(0, 0, 0, TouchButton.ButtonHeight)
        {
            _cancelText = new FittedText(cancelText, Style.Body);
            _acceptText = acceptText is null ? null : new FittedText(acceptText, Style.Body);
            _cancel = cancel;
            _accept = accept;
        }

        public override void Paint(Painter painter, int top)
        {
            Place(painter, top, out int cancelLeft, out int cancelWidth, out int acceptLeft, out int acceptWidth);
            TouchButton.PaintShape(painter, cancelLeft, top, cancelWidth, Height, true, PressedItem == Cancel);
            if (Style.IsColumn && _acceptText is not null)
            {
                Frame cross = TouchSkin.GetFrame("button.command.cancel");
                painter.DrawPicture(cross, cancelLeft, top, cancelWidth, Height);
            }
            else
            {
                PaintWord(painter, _cancelText, cancelLeft, cancelWidth, top);
            }

            if (_acceptText is not null)
            {
                TouchButton.PaintShape(painter, acceptLeft, top, acceptWidth, Height, false, PressedItem == Accept);
                PaintWord(painter, _acceptText, acceptLeft, acceptWidth, top);
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (y < top || y >= top + Height)
            {
                return NoItem;
            }

            Place(painter, top, out int cancelLeft, out int cancelWidth, out int acceptLeft, out int acceptWidth);
            if (x >= cancelLeft && x < cancelLeft + cancelWidth)
            {
                return Cancel;
            }

            return _acceptText is not null && x >= acceptLeft && x < acceptLeft + acceptWidth ? Accept : NoItem;
        }

        public override void Tap(int item)
        {
            if (item == Cancel)
            {
                _cancel();
            }
            else if (item == Accept && _acceptText is not null)
            {
                _accept();
            }
        }

        /// <summary>Where the buttons are across the canvas: the halves of a phone's card, or in the middle of a column.</summary>
        private void Place(Painter painter, int top, out int cancelLeft, out int cancelWidth, out int acceptLeft, out int acceptWidth)
        {
            acceptLeft = 0;
            acceptWidth = 0;
            if (!Style.IsColumn)
            {
                int room = painter.WidthAt(top, Height);
                cancelLeft = painter.CenterX - (room / 2);
                cancelWidth = room;
                if (_acceptText is not null)
                {
                    cancelWidth = (room - ScreenGap) / 2;
                    acceptWidth = cancelWidth;
                    acceptLeft = cancelLeft + room - acceptWidth;
                }

                return;
            }

            if (_acceptText is null)
            {
                cancelWidth = WidthFor(_cancelText);
                cancelLeft = painter.CenterX - (cancelWidth / 2);
                return;
            }

            cancelWidth = Height;
            acceptWidth = WidthFor(_acceptText);
            cancelLeft = painter.CenterX - ((cancelWidth + ColumnGap + acceptWidth) / 2);
            acceptLeft = cancelLeft + cancelWidth + ColumnGap;
        }

        private static int WidthFor(FittedText word)
        {
            return Math.Max(MinColumnWidth, word.FullWidth + (ColumnPadding * 2));
        }

        private void PaintWord(Painter painter, FittedText word, int left, int width, int top)
        {
            Font font = Style.Body;
            painter.DrawText(word.For(width), font, TouchSkin.TextColor, left + ((width - word.WidthFor(width)) / 2), top + ((Height - font.Height) / 2));
        }
    }
}
