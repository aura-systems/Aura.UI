// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>An element that is a component of the screen: the app's code can show it and hide it.</summary>
    internal class ComponentElement : LayoutElement
    {
        private readonly ScreenLayout _layout;
        private readonly TouchComponent _component;

        public ComponentElement(string id, string kind, ScreenLayout layout, TouchComponent component) : base(id, kind)
        {
            _layout = layout;
            _component = component;
        }

        public override void SetShown(bool shown)
        {
            _layout.SetShown(_component, shown);
        }
    }
}
