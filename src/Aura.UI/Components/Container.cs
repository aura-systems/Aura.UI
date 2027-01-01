// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Skins;

namespace Aura.UI.Components
{
    /// <summary>
    /// A component that owns the components on it: it updates them, and when one of them changed it
    /// draws its frame again and all of them over it. The kit draws a component into its parent
    /// but leaves the parent to say when; this is the answer for an interface made of touch
    /// components, the same for a bar and for a whole screen.
    /// </summary>
    public class Container : Component
    {
        /// <summary>The components on it when it was last drawn, in their order.</summary>
        private readonly List<Component> _drawnChildren = [];

        /// <summary>Whether more than the components on it changed since it was last drawn.</summary>
        private bool _isChanged = true;

        /// <param name="frame">The frame of a skin drawn under the components, null for nothing under them.</param>
        public Container(int x, int y, int width, int height, Frame? frame = null) : base(x, y, width, height)
        {
            SetNormalFrame(frame);
        }

        /// <summary>Updates the visible children. A container has no look of its own under the pointer.</summary>
        public override void Update()
        {
            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                if (child.Visible)
                {
                    child.Update();
                }
            }
        }

        /// <summary>
        /// Whether anything on the container changed, however deep: it is then to be drawn again. The
        /// host asks its root containers once the frame's updates are done, before it draws the frame.
        /// </summary>
        public virtual bool HasChanged()
        {
            bool changed = IsDirty() || ForceDirty;
            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                if (!child.Visible)
                {
                    continue;
                }

                if (child is Container container)
                {
                    changed |= container.HasChanged();
                }
                else
                {
                    changed |= child.IsDirty() || child.ForceDirty;
                }
            }

            if (changed)
            {
                MarkChildChanged();
            }

            return changed;
        }

        public override void MarkDirty()
        {
            _isChanged = true;
            base.MarkDirty();
        }

        /// <summary>The container is to be drawn again for the components on it, and for nothing else.</summary>
        protected void MarkChildChanged()
        {
            base.MarkDirty();
        }

        /// <summary>A container that did not change itself changes the screen only where the components on it did.</summary>
        internal override void InvalidateChanges()
        {
            if (_isChanged || ForceDirty || HasMoved || !HasDrawnChildren())
            {
                base.InvalidateChanges();
                return;
            }

            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                if (child.IsDirty() || child.ForceDirty || child.HasMoved)
                {
                    child.InvalidateChanges();
                }
            }
        }

        internal override void TakeDrawnArea()
        {
            base.TakeDrawnArea();
            _isChanged = false;
            _drawnChildren.Clear();
            for (int i = 0; i < Children.Count; i++)
            {
                _drawnChildren.Add(Children[i]);
                Children[i].TakeDrawnArea();
            }
        }

        /// <summary>Whether the components on it are the ones that were there when it was last drawn, in the same order.</summary>
        private bool HasDrawnChildren()
        {
            if (_drawnChildren.Count != Children.Count)
            {
                return false;
            }

            for (int i = 0; i < Children.Count; i++)
            {
                if (!ReferenceEquals(_drawnChildren[i], Children[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            DrawFrame(Frame, 0, 0, Width, Height);
            DrawBackground();

            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                if (!child.Visible)
                {
                    continue;
                }

                // One that did not change still has its picture. A container's is made of others, which it looks at itself.
                if (child.IsDirty() || child.ForceDirty || child is Container)
                {
                    child.Draw(this);
                    child.MarkCleaned();
                }
                else
                {
                    child.DrawInParent();
                }
            }
        }

        /// <summary>Draws what sits under the children, over the container's frame. Nothing by default.</summary>
        protected virtual void DrawBackground()
        {
        }
    }
}
