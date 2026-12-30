// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>A Switch of a Row: whether it is on.</summary>
    internal sealed class SwitchElement : LayoutElement
    {
        private readonly Switch _switch;

        public override bool IsChecked
        {
            get => _switch.IsChecked;
            set => _switch.IsChecked = value;
        }

        public SwitchElement(string id, Switch control) : base(id, "Switch")
        {
            _switch = control;
        }
    }
}
