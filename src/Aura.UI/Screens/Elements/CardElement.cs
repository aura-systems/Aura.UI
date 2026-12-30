// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Card of a layout: its rows, for the code that gives it others, and the one last tapped.</summary>
    internal sealed class CardElement : ComponentElement
    {
        private readonly Card _card;

        public override int SelectedIndex => _card.SelectedIndex;

        public CardElement(string id, ScreenLayout layout, Card card) : base(id, "Card", layout, card)
        {
            _card = card;
        }

        public override void SetCardRows(IReadOnlyList<CardRow> rows)
        {
            _card.SetRows(rows);
        }
    }
}
