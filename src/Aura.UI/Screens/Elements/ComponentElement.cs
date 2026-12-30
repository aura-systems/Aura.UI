// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>An element that is a component of the screen: the app's code can show it and hide it.</summary>
    internal class ComponentElement : ScreenElement
    {
        private readonly ScreenLayout _layout;
        private readonly TouchComponent _component;

        public override bool Visible
        {
            get => _layout.IsShown(_component);
            set => _layout.SetShown(_component, value);
        }

        public ComponentElement(string id, string kind, ScreenLayout layout, TouchComponent component) : base(id, kind)
        {
            _layout = layout;
            _component = component;
        }
    }
}
