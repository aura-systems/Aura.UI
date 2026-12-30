// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;

namespace Aura.UI.Touch
{
    /// <summary>
    /// An on/off switch, on the right of a row of a <see cref="Card"/>: a tap moves the knob to the
    /// other side. The skin holds the whole switch as one picture for each side.
    /// </summary>
    public sealed class Switch
    {
        private bool _checked;

        /// <summary>Tells the card that holds the switch that it changed.</summary>
        internal Action? Repaint { get; set; }

        /// <summary>Called after a tap turned the switch on or off.</summary>
        public Action? Changed { get; set; }

        /// <summary>Whether the switch is on. Setting it does not call Changed.</summary>
        public bool IsChecked
        {
            get => _checked;
            set
            {
                if (value != _checked)
                {
                    _checked = value;
                    Repaint?.Invoke();
                }
            }
        }

        public Switch(bool isChecked = false)
        {
            _checked = isChecked;
        }
    }
}
