// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch
{
    /// <summary>The card on a phone: one panel, a line between two rows, the value on the right.</summary>
    public sealed partial class Card
    {
        private const int PhoneRowHeight = 80;
        private const int PhonePadding = 20;

        private void PaintOnPhone(Painter painter, CardRow row, int index, int x, int y, int width)
        {
            if (PressedItem == RowItem(index))
            {
                painter.DrawFrame(Theme.GetFrame("list.selection"), x, y, width, row.Height);
            }

            int textY = y + ((row.Height - Style.Body.Height) / 2);
            painter.DrawText(row.Title, Style.Body, Theme.Colors.Text, x + PhonePadding, textY);

            int right = x + width - PhonePadding;
            int accessory = PaintAccessory(painter, row, PressedItem == SwitchItem(index), x + width, y);
            right -= accessory == 0 ? 0 : accessory + PhonePadding;

            // A value too long for what its title leaves is cut there.
            int room = right - x - PhonePadding - row.FittedTitle.FullWidth;
            painter.DrawText(row.FittedValue.For(room), Style.Body, Theme.Colors.DimText, right - row.FittedValue.WidthFor(room), textY);

            if (index < _rows.Count - 1)
            {
                // The skin places the line at the bottom of the rectangle and stretches it across.
                painter.DrawFrame(Theme.GetFrame("list.separator"), x + PhonePadding, y, width - (PhonePadding * 2), row.Height);
            }
        }
    }
}
