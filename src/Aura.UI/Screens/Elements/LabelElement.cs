// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>A Label of a layout: its text.</summary>
    internal sealed class LabelElement : ComponentElement
    {
        private readonly Label _label;

        public override string Text
        {
            get => _label.Text;
            set => _label.Text = value;
        }

        public LabelElement(string id, ScreenLayout layout, Label label) : base(id, "Label", layout, label)
        {
            _label = label;
        }
    }
}
