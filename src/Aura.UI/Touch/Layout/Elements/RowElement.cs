// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>A Row of a Card: its text is its value. Its label is the layout's.</summary>
    internal sealed class RowElement : LayoutElement
    {
        private readonly CardRow _row;

        public RowElement(string id, CardRow row) : base(id, "Row")
        {
            _row = row;
        }

        public override void SetText(string text)
        {
            _row.Value = text;
        }

        public override string GetText()
        {
            return _row.Value;
        }
    }
}
