// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A row of a <see cref="Card"/>: a title, and a value or a switch. A row with a Click lights
    /// up under the finger, and shows an arrow when it has no switch; one without only tells. A row
    /// can have a value, a switch and a Click: a tap on the switch turns it, and one on the rest of
    /// the row calls Click.
    /// </summary>
    public sealed class CardRow
    {
        private string _value;

        /// <summary>Tells the card that holds the row that it changed.</summary>
        internal Action? Repaint { get; set; }

        /// <summary>What the row is about.</summary>
        public string Title { get; }

        /// <summary>What the row says of it.</summary>
        public string Value
        {
            get => _value;
            set
            {
                if (value != _value)
                {
                    _value = value;
                    FittedValue.Text = value;
                    Repaint?.Invoke();
                }
            }
        }

        /// <summary>The row's switch, null for a row that has none.</summary>
        public Switch? Switch { get; }

        /// <summary>Called on a tap on the row, null for a row that only tells.</summary>
        public Action? Click { get; }

        /// <summary>Whether the row has a switch, and a Click of its own.</summary>
        internal bool HasBoth => Switch is not null && Click is not null;

        internal FittedText FittedTitle { get; }

        internal FittedText FittedValue { get; }

        /// <summary>In a column, the lines of the value, or of the title of a row that has a switch alone.</summary>
        internal List<FittedText> Lines { get; } = [];

        /// <summary>Where the row's top is in its card, and its height, which the card sets when it is measured.</summary>
        internal int Top { get; set; }

        internal int Height { get; set; }

        public CardRow(string title, string value, Switch? control = null, Action? click = null)
        {
            Title = title;
            _value = value;
            Switch = control;
            Click = click;
            FittedTitle = new FittedText(title, TouchSkin.Style.Small);
            FittedValue = new FittedText(value, TouchSkin.Style.Body);
        }
    }
}
