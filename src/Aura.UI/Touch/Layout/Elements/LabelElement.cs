// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>A Label of a layout: its text.</summary>
    internal sealed class LabelElement : ComponentElement
    {
        private readonly TouchLabel _label;

        public LabelElement(string id, ScreenLayout layout, TouchLabel label) : base(id, "Label", layout, label)
        {
            _label = label;
        }

        public override void SetText(string text)
        {
            _label.Text = text;
        }

        public override string GetText()
        {
            return _label.Text;
        }
    }
}
