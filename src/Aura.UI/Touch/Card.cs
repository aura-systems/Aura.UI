// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Components;

namespace Aura.UI.Touch
{
    /// <summary>A panel that groups rows and components on a screen: the skin's frame of a list.</summary>
    public sealed class Card : Container
    {
        public Card(int x, int y, int width, int height) : base(x, y, width, height, "list")
        {
        }

        /// <summary>
        /// A card of rows, one under the other, as wide as the card and as tall as its rows.
        /// </summary>
        public static Card OfRows(int width, params CardRow[] rows)
        {
            Card card = new(0, 0, width, rows.Length * CardRow.RowHeight);
            for (int i = 0; i < rows.Length; i++)
            {
                CardRow row = rows[i];
                row.Y = i * CardRow.RowHeight;
                row.ShowSeparator = i < rows.Length - 1;
                card.AddChild(row);
            }

            return card;
        }

        /// <summary>
        /// Puts a component on the right of a row of the card, centered on the row's height: a
        /// <see cref="Switch"/>, in place of the row's value.
        /// </summary>
        /// <param name="rightPadding">Space between the component and the card's right edge.</param>
        public void AddAccessory(CardRow row, Component accessory, int rightPadding)
        {
            accessory.X = Width - rightPadding - accessory.Width;
            accessory.Y = row.Y + ((row.Height - accessory.Height) / 2);
            AddChild(accessory);
        }
    }
}
