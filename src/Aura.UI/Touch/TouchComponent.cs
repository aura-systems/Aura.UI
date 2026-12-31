// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Input;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The base of the components made for a finger. A component says how high it is for a width,
    /// paints itself with a <see cref="Painter"/>, says which of its items is at a place (a row, a
    /// command, a key), and does what a tap on an item is for.
    /// <para>
    /// On its own it is a component of the kit as the others: it has a canvas, and follows the
    /// finger in its <see cref="Update"/>. A tap is a press and a release that both land on the
    /// same item, so a finger that slides off cancels it.
    /// </para>
    /// <para>
    /// What holds others (a watch's view, a <see cref="Dialog"/>, a
    /// <see cref="ButtonRow"/>) paints them on its own canvas and follows the finger for them:
    /// they then have no canvas, and tell their holder when they changed.
    /// </para>
    /// </summary>
    public abstract class TouchComponent : Component
    {
        /// <summary>What <see cref="ItemAt"/> answers where nothing takes a tap.</summary>
        public const int NoItem = -1;

        /// <summary>Tells what holds the component that it changed, null for one on its own.</summary>
        private Action? _changed;

        private Painter? _painter;

        /// <summary>The item the finger went down on, which a release on it taps.</summary>
        private int _heldItem = NoItem;
        private int _pressedItem = NoItem;

        /// <summary>The item that is under the finger, <see cref="NoItem"/> for none.</summary>
        public int PressedItem
        {
            get => _pressedItem;
            protected internal set
            {
                if (value != _pressedItem)
                {
                    _pressedItem = value;

                    // What holds the component is what pressed it: it knows.
                    base.MarkDirty();
                }
            }
        }

        /// <summary>Where the component's top is in what holds it, which sets it when it places what it holds.</summary>
        internal int Top { get; set; }

        /// <summary>The component's height, once measured. On a watch, one of no height takes no place.</summary>
        public int MeasuredHeight { get; protected set; }

        /// <summary>The space a watch leaves above the component.</summary>
        internal virtual int GapAbove => 14;

        /// <summary>On its own canvas, how wide what the component paints is, in the canvas's middle.</summary>
        protected virtual int PaintedWidth => Width;

        /// <summary>How the components are arranged.</summary>
        protected static Style Style => Theme.Style;

        protected TouchComponent(int x, int y, int width, int height) : base(x, y, width, height)
        {
        }

        /// <summary>Works out the component's height, for a place that wide.</summary>
        public virtual void Measure(int width)
        {
            MeasuredHeight = Height;
        }

        /// <summary>Paints the component, its top at that height of the painter's canvas.</summary>
        public abstract void Paint(Painter painter, int top);

        /// <summary>The item that takes a tap at that place of the painter's canvas, when the component's top is at that height.</summary>
        public virtual int ItemAt(Painter painter, int top, int x, int y)
        {
            return NoItem;
        }

        /// <summary>The finger lifted on that item.</summary>
        public virtual void Tap(int item)
        {
        }

        /// <summary>Whether that item answers a finger that stays on it. Where it does not, a long press is a tap.</summary>
        public virtual bool CanHold(int item)
        {
            return false;
        }

        /// <summary>The finger stayed on that item.</summary>
        public virtual void Hold(int item)
        {
        }

        /// <summary>
        /// On a watch, whether a finger that went down on that item can slide to another one, which
        /// is then the one it taps, where it would scroll the screen from any other item.
        /// </summary>
        internal virtual bool Slides(int item)
        {
            return false;
        }

        /// <summary>
        /// The component is held by another, which paints it and follows the finger for it: the
        /// window manager has nothing to do with it.
        /// </summary>
        /// <param name="changed">Called each time the component changed: it may want another height.</param>
        internal void HoldIn(Action changed)
        {
            _changed = changed;
            Components.Remove(this);
        }

        public override void MarkDirty()
        {
            base.MarkDirty();
            _changed?.Invoke();
        }

        /// <summary>Follows the finger, for a component on its own.</summary>
        public override void Update()
        {
            PointerManager pointer = Gui.Pointer;
            int under = ItemUnder(pointer);
            if (pointer.IsLeftPressOn(this))
            {
                _heldItem = under;
            }
            else if (_heldItem != NoItem && !pointer.IsLeftButtonDown)
            {
                // A tap is the release seen on the item. A component hidden while it was held (Back
                // from a key) comes back with the button already up: that one is not a tap.
                int held = _heldItem;
                _heldItem = NoItem;
                PressedItem = NoItem;
                if (under == held && pointer.IsLeftButtonReleased)
                {
                    Tap(held);
                }
            }

            PressedItem = _heldItem != NoItem && under == _heldItem ? under : NoItem;
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            Paint(OwnPainter(), 0);
        }

        /// <summary>The item under the pointer, for a component on its own.</summary>
        protected int ItemUnder(PointerManager pointer)
        {
            return IsInside(pointer.X, pointer.Y) ? ItemAt(OwnPainter(), 0, pointer.X - AbsoluteX, pointer.Y - AbsoluteY) : NoItem;
        }

        /// <summary>What paints the component on its own canvas, which another size makes anew.</summary>
        private Painter OwnPainter()
        {
            if (_painter is null || !ReferenceEquals(_painter.Canvas, GetBuffer()))
            {
                _painter = Painter.Flat(GetBuffer(), PaintedWidth);
            }

            return _painter;
        }
    }
}
