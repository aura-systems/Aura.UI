// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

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
                MarkDirty();
            }

            return changed;
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            DrawFrame(Frame, 0, 0, Width, Height);
            DrawBackground();

            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                if (child.Visible)
                {
                    child.Draw(this);
                    child.MarkCleaned();
                }
            }
        }

        /// <summary>Draws what sits under the children, over the container's frame. Nothing by default.</summary>
        protected virtual void DrawBackground()
        {
        }
    }
}
