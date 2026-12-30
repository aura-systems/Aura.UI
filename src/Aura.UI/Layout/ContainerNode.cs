/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Layout element holding others
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System.Collections.Generic;

namespace Aura.UI.Layout
{
    /// <summary>
    /// An element holding other elements.
    /// </summary>
    public abstract class ContainerNode : LayoutNode
    {
        public List<LayoutNode> Children = new List<LayoutNode>();
        public Thickness Padding;

        private bool _visible = true;

        /// <summary>
        /// Hiding a container hides all its elements, showing it shows them all again.
        /// </summary>
        public override bool Visible
        {
            get
            {
                return _visible;
            }
            set
            {
                _visible = value;

                foreach (LayoutNode child in Children)
                {
                    child.Visible = value;
                }
            }
        }
    }
}
