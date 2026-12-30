// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Row of a Card: its text is its value. Its label is the layout's.</summary>
    internal sealed class RowElement : ScreenElement
    {
        private readonly CardRow _row;

        public override string Text
        {
            get => _row.Value;
            set => _row.Value = value;
        }

        public RowElement(string id, CardRow row) : base(id, "Row")
        {
            _row = row;
        }
    }
}
