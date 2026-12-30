// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Swatches of a layout: its colors, and the one chosen.</summary>
    internal sealed class SwatchesElement : ComponentElement
    {
        private readonly Swatches _swatches;

        public override int SelectedIndex
        {
            get => _swatches.SelectedIndex;
            set => _swatches.SelectedIndex = value;
        }

        public SwatchesElement(string id, ScreenLayout layout, Swatches swatches) : base(id, "Swatches", layout, swatches)
        {
            _swatches = swatches;
        }

        /// <exception cref="ScreenException">More colors than the grid has room for.</exception>
        public override void SetColors(IReadOnlyList<int> colors)
        {
            if (colors.Count > _swatches.Capacity)
            {
                throw new ScreenException($"Swatches '{Id}' has room for {_swatches.Capacity} colors, and was given {colors.Count}.");
            }

            _swatches.SetColors(colors);
        }
    }
}
