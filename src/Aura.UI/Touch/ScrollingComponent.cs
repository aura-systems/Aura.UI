// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Input;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A touch component that scrolls what it holds inside a frame of its own, on a phone's screen:
    /// a finger that moves along it drags what it shows, which goes on a little after the finger
    /// lifts. A press and a release on the same item are a tap, as everywhere, and a finger that
    /// stays is a hold. On a watch nothing scrolls on its own: the view does, and the component
    /// is as high as what it holds.
    /// </summary>
    public abstract class ScrollingComponent : TouchComponent
    {
        private const int ThumbWidth = 6;
        private const int ThumbInset = 6;
        private const int MinThumbHeight = 40;

        private readonly Scroller _scroller = new();

        /// <summary>True from the press on the component until the finger lifts.</summary>
        private bool _tracking;

        /// <summary>The finger moved far enough to drag: it taps nothing when it lifts.</summary>
        private bool _dragging;

        private int _heldItem = NoItem;
        private int _pressY;
        private int _pressOffset;
        private long _pressTime;

        /// <summary>How far what the component holds is scrolled: the pixel of it at the top.</summary>
        protected int Offset { get; private set; }

        /// <summary>The height of all the component holds.</summary>
        protected abstract int ContentHeight { get; }

        /// <summary>How far it can be scrolled: what of it the component has no room for.</summary>
        protected int MaxOffset => Math.Max(0, ContentHeight - Height);

        protected ScrollingComponent(int x, int y, int width, int height) : base(x, y, width, height)
        {
        }

        /// <summary>The component was given another height: what it holds stays within it.</summary>
        public override void SetSize(int width, int height)
        {
            base.SetSize(width, height);
            ScrollTo(Offset);
        }

        public override void Update()
        {
            PointerManager pointer = Gui.Pointer;
            long now = Scroller.Now;
            if (pointer.IsLeftPressOn(this))
            {
                // A finger on what still moves stops it, and taps nothing.
                bool moving = _scroller.IsMoving;
                _tracking = true;
                _dragging = false;
                _pressY = pointer.Y;
                _pressOffset = Offset;
                _pressTime = now;
                _scroller.Press(pointer.Y, now);
                Hold(pointer, moving);
            }
            else if (_tracking && pointer.IsLeftButtonDown)
            {
                Track(pointer, now);
            }
            else if (_tracking)
            {
                Release(pointer, now);
            }
            else
            {
                int step = _scroller.Glide(now);
                if (step != 0 && !ScrollTo(Offset + step))
                {
                    _scroller.Stop();
                }
            }
        }

        /// <summary>Scrolls to that pixel, or as near as what the component holds goes, and stops what was moving.</summary>
        protected void JumpTo(int offset)
        {
            _scroller.Stop();
            ScrollTo(offset);
        }

        /// <summary>
        /// Paints, over a frame that holds more than it has room for, its round corners again, which
        /// a row cut by the frame's edge was drawn over, and on its right the thumb that says where
        /// it is scrolled.
        /// </summary>
        protected void PaintThumb(Painter painter)
        {
            int scrollable = MaxOffset;
            if (scrollable <= 0)
            {
                return;
            }

            painter.DrawFrame(Theme.GetFrame("list.mask"), 0, 0, Width, Height);
            int rail = Height - (ThumbInset * 2);
            int height = Math.Max(MinThumbHeight, (int)((long)rail * Height / (Height + scrollable)));
            int top = ThumbInset + (int)((long)(rail - height) * Offset / scrollable);
            painter.DrawFrame(Theme.GetFrame("rail.vertical.thumb"), Width - ThumbInset - ThumbWidth, top, ThumbWidth, height);
        }

        /// <summary>What the component holds changed: a finger that is down keeps the item at its place, unless it is gone.</summary>
        /// <param name="count">How many items there are now.</param>
        protected void KeepWithin(int count)
        {
            if (_heldItem >= count)
            {
                Release();
            }

            ScrollTo(Offset);
        }

        private void Hold(PointerManager pointer, bool moving)
        {
            _heldItem = moving ? NoItem : ItemUnder(pointer);
            PressedItem = _heldItem;
        }

        private void Release()
        {
            _heldItem = NoItem;
            PressedItem = NoItem;
        }

        private void Track(PointerManager pointer, long now)
        {
            int moved = pointer.Y - _pressY;
            if (!_dragging && Math.Abs(moved) > Style.DragDistance && MaxOffset > 0)
            {
                _dragging = true;
                _scroller.StartDrag(pointer.Y, now);
                Release();
            }

            if (_dragging)
            {
                // From where the press found it: a finger past the end finds its place again when it comes back.
                _scroller.Drag(pointer.Y, now);
                ScrollTo(_pressOffset - moved);
            }
            else if (_heldItem != NoItem && CanHold(_heldItem) && now - _pressTime >= Style.HoldMilliseconds)
            {
                // The release that follows is no tap.
                int item = _heldItem;
                Release();
                Hold(item);
            }
        }

        private void Release(PointerManager pointer, long now)
        {
            _tracking = false;
            if (_dragging)
            {
                _dragging = false;
                _scroller.Lift(now);
                return;
            }

            // A tap is the release seen on the item. A component hidden while it was held comes back
            // with the button already up: that one is not a tap.
            int held = _heldItem;
            Release();
            if (held != NoItem && pointer.IsLeftButtonReleased && ItemUnder(pointer) == held)
            {
                Tap(held);
            }
        }

        /// <returns>False when it was already there: at that end, or nothing to scroll.</returns>
        private bool ScrollTo(int offset)
        {
            int clamped = Math.Clamp(offset, 0, MaxOffset);
            if (clamped == Offset)
            {
                return false;
            }

            Offset = clamped;
            MarkDirty();
            return true;
        }
    }
}
