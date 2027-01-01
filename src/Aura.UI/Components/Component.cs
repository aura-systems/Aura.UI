/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Element base class
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Drawing;
using Aura.UI.Skins;
using Cosmos.Kernel.System.Graphics;
using Cosmos.Kernel.System.Graphics.Fonts;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Components
{
    public class Component : IDisposable
    {
        public static List<Component> Components = new List<Component>();

        public int AbsoluteX
        {
            get
            {
                return _absoluteX;
            }
        }

        public int AbsoluteY
        {
            get
            {
                return _absoluteY;
            }
        }

        public int X
        {
            get
            {
                return _bounds.Left;
            }
            set
            {
                int width = Width;
                _bounds.Left = value;
                _bounds.Right = value + width;

                ComputeAbsoluteX();
            }
        }

        public int Y
        {
            get
            {
                return _bounds.Top;
            }
            set
            {
                int height = Height;
                _bounds.Top = value;
                _bounds.Bottom = value + height;

                ComputeAbsoluteY();
            }
        }

        public int Width
        {
            get
            {
                return _bounds.Right - _bounds.Left;
            }
        }

        public int Height
        {
            get
            {
                return _bounds.Bottom - _bounds.Top;
            }
        }

        /// <summary>
        /// Whether the component is one its parent shows. It is the component's own: showing or
        /// hiding a component leaves the ones on it as they are (<see cref="IsShown"/>).
        /// </summary>
        public bool Visible { get; set; } = true;

        /// <summary>Whether the component is on the screen: it is visible, and so is all that holds it.</summary>
        public bool IsShown
        {
            get
            {
                for (Component component = this; component != null; component = component.IsRoot ? null : component.Parent)
                {
                    if (!component.Visible)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// Size the content wants (a label's text, a picture's image), -1 when the component has
        /// none: a layout then keeps the size it was created with.
        /// </summary>
        public virtual int PreferredWidth => -1;
        public virtual int PreferredHeight => -1;

        public bool ForceDirty { get; set; }
        /// <summary>
        /// The menu a right click on the component opens, null for none.
        /// </summary>
        public IPopup ContextMenu { get; set; }

        public Component Parent { get; set; }
        public List<Component> Children { get; set; }
        public int zIndex { get; set; }
        public bool IsRoot { get; set; }
        public Frame Frame { get; set; }
        public ComponentState State { get; set; }

        /// <summary>
        /// How opaque the window manager composes the component on the screen, when it is a root
        /// component: 255 is as drawn, 0 invisible.
        /// </summary>
        public byte Opacity { get; set; } = 0xFF;

        private Bounds _bounds;

        /// <summary>What the component draws in, made the first time it is asked for: one that something else paints has none.</summary>
        private Canvas _buffer;

        private Canvas _cacheBuffer;
        private bool _dirty;

        private Frame _normalFrame;
        private Frame _highlightedFrame;
        private Frame _pressedFrame;

        private int _absoluteX;
        private int _absoluteY;

        /// <summary>Where the component was on the screen when it was last drawn, empty when it was not shown.</summary>
        private Rectangle _drawnArea;

        private Canvas Buffer => _buffer ??= NewBuffer(Width, Height);

        /// <summary>Where the component is on the screen.</summary>
        internal Rectangle ScreenArea => new Rectangle(_absoluteX, _absoluteY, Width, Height);

        /// <summary>Whether the component came, went, moved or changed size since it was last drawn.</summary>
        internal bool HasMoved => _drawnArea != ShownArea;

        private Rectangle ShownArea => Visible ? ScreenArea : Rectangle.Empty;

        public Component(int x, int y, int width, int height)
        {
            _bounds = new Bounds(y, x, y + height, x + width);
            _dirty = true;
            ForceDirty = false;
            IsRoot = true;
            Children = new List<Component>();
            zIndex = 0;
            Gui.Windows.AddComponent(this);
            State = ComponentState.Normal;

            // A new component is a root: its absolute position is its position. Without this it
            // stayed (0, 0) until the component was moved, and IsInside looked in the wrong place.
            ComputeAbsoluteCoordinates();
        }

        public virtual void Update()
        {
            bool isInside = IsInside(Gui.Pointer.X, Gui.Pointer.Y);
            ComponentState prevState = State;

            if (isInside && State != ComponentState.Highlighted)
            {
                State = ComponentState.Highlighted;
                MarkDirty();
            }
            else if (!isInside && State != ComponentState.Normal)
            {
                State = ComponentState.Normal;
                MarkDirty();
            }

            if (prevState != State)
            {
                UpdateFrame();
            }
        }

        public void UpdateFrame()
        {
            switch (State)
            {
                case ComponentState.Normal:
                    Frame = _normalFrame;
                    break;
                case ComponentState.Highlighted:
                    Frame = _highlightedFrame;
                    break;
                case ComponentState.Pressed:
                    Frame = _pressedFrame;
                    break;
            }
        }

        /// <summary>
        /// Draws the frame (nine-slice skin regions) over the whole component. The regions do not
        /// overlap and start from a transparent buffer, so the transparent pixels of the corners
        /// stay transparent (rounded corners) and a redraw does not blend a translucent pixel twice.
        /// </summary>
        public virtual void Draw()
        {
            if (Frame != null && Frame.Regions.Length > 0)
            {
                Clear(Color.Transparent);
                DrawFrame(Frame, 0, 0, Width, Height);
            }
        }

        /// <summary>
        /// Draws a skin frame's regions over that rectangle of the buffer, blending (a part of the
        /// component: a scroll bar's rail and thumb).
        /// </summary>
        protected void DrawFrame(Frame frame, int x, int y, int width, int height)
        {
            FrameDrawing.Draw(Buffer, frame, x, y, width, height);
        }

        public virtual void Draw(Component component)
        {
            Draw();

            // Blend over the parent's background, not over this component's previous pixels: a
            // translucent pixel (a logo's shadow, a skin's rounded corner) blended onto itself gets
            // darker on every redraw.
            component.RestoreBackground(X, Y, Width, Height);
            component.Buffer.DrawCanvas(Buffer, X, Y);
        }

        public void DrawInParent()
        {
            if (!IsRoot)
            {
                Parent.Buffer.DrawCanvas(Buffer, X, Y);
            }
        }

        /// <summary>
        /// An off-screen canvas for a component of that size (a negative size from a shrunk window is empty).
        /// </summary>
        private static Canvas NewBuffer(int width, int height)
        {
            return new Canvas(Math.Max(0, width), Math.Max(0, height));
        }

        /// <summary>
        /// Copies the buffer into the cache buffer, allocated on first use: only windows being moved or
        /// resized use it, and a screen-sized component (desktop, login screen) would pay a second
        /// screen buffer for nothing.
        /// </summary>
        public void SaveCacheBuffer()
        {
            if (_cacheBuffer == null || _cacheBuffer.Width != Width || _cacheBuffer.Height != Height)
            {
                _cacheBuffer = NewBuffer(Width, Height);
            }

            // An exact copy, transparent pixels included (DrawCanvas would blend them over the old cache).
            _cacheBuffer.DrawArray(Buffer.GetBuffer(), 0, 0, Width, Height);
        }

        public void DrawCacheBuffer()
        {
            if (_cacheBuffer != null)
            {
                Buffer.DrawArray(_cacheBuffer.GetBuffer(), 0, 0, Width, Height);
            }
        }

        /// <summary>
        /// Copies that rectangle of the cache buffer (an app window's background, saved without its
        /// components) back into the buffer. Nothing without a cache buffer of the current size.
        /// </summary>
        private void RestoreBackground(int x, int y, int width, int height)
        {
            if (_cacheBuffer == null || _cacheBuffer.Width != Width || _cacheBuffer.Height != Height)
            {
                return;
            }

            int left = Math.Max(0, x);
            int top = Math.Max(0, y);
            int right = Math.Min(Width, x + width);
            int bottom = Math.Min(Height, y + height);

            if (right <= left)
            {
                return;
            }

            int[] cache = _cacheBuffer.GetBuffer();
            int[] buffer = Buffer.GetBuffer();

            for (int row = top; row < bottom; row++)
            {
                int index = row * Width + left;
                Array.Copy(cache, index, buffer, index, right - left);
            }
        }

        /// <summary>
        /// The left button went down on the component. An open menu takes the click, and closes.
        /// </summary>
        public virtual void HandleLeftClick()
        {
            IPopup menu = Gui.Windows.ContextMenu;

            if (menu != null && menu.Opened)
            {
                menu.TakeClick(Gui.Pointer.X, Gui.Pointer.Y);
            }
        }

        /// <summary>
        /// The second click of a double click, on the component under the mouse. Nothing by
        /// default: a click that quick after another is dropped.
        /// </summary>
        public virtual void HandleLeftDoubleClick()
        {
        }

        /// <summary>
        /// The right button went down on the component: the menu that is open closes, and the
        /// component's own, when it has one, opens there.
        /// </summary>
        public virtual void HandleRightClick()
        {
            IPopup open = Gui.Windows.ContextMenu;

            if (open != null && open.Opened)
            {
                open.Close();
            }

            if (ContextMenu != null)
            {
                ContextMenu.OpenAt(Gui.Pointer.X, Gui.Pointer.Y);
            }
        }

        /// <summary>
        /// Whether a click on the component does something: the window manager outlines those that do in its Debug.
        /// </summary>
        public virtual bool IsClickable => false;

        public bool IsInside(int x, int y)
        {
            return x >= AbsoluteX && x <= AbsoluteX + Width && y >= AbsoluteY && y <= AbsoluteY + Height;
        }

        /// <summary>
        /// The largest width or height Resize accepts.
        /// </summary>
        public const int MaxSize = 999;

        public virtual void Resize(int width, int height)
        {
            if (width <= 0 || width > MaxSize || height <= 0 || height > MaxSize)
            {
                return;
            }

            if (width % 2 != 0)
            {
                width++;
            }

            int deltaWidth = width - Width;

            _bounds = new Bounds(Y, X, Y + height, X + width);
            _buffer = null;
            _cacheBuffer = null;

            OnResized(deltaWidth);
            Draw();
            SaveCacheBuffer();
        }

        /// <summary>
        /// Called by Resize once the component has its new size, before it redraws: the place to
        /// move the children anchored to the right edge.
        /// </summary>
        protected virtual void OnResized(int deltaWidth)
        {
        }

        /// <summary>
        /// Gives the component a new size and blank buffers, without the window limits of Resize and
        /// without moving the children. For the screen-sized components after a resolution change,
        /// and the components a layout stretches.
        /// </summary>
        public virtual void SetSize(int width, int height)
        {
            // Drop the old buffers first, so a collection during the allocation can reclaim them.
            _buffer = null;
            _cacheBuffer = null;

            _bounds = new Bounds(Y, X, Y + height, X + width);

            ComputeAbsoluteCoordinates();
            MarkDirty();
        }

        public virtual bool IsDirty()
        {
            return _dirty;
        }

        public virtual void MarkDirty()
        {
            _dirty = true;
        }

        public virtual void MarkCleaned()
        {
            _dirty = false;
        }

        /// <summary>
        /// Tells the window manager what of the screen the draw that follows changes: where the
        /// component was, and where it is.
        /// </summary>
        internal virtual void InvalidateChanges()
        {
            Gui.Windows.Invalidate(_drawnArea);
            TakeDrawnArea();
            Gui.Windows.Invalidate(_drawnArea);
        }

        /// <summary>The component is about to be drawn where it is now.</summary>
        internal virtual void TakeDrawnArea()
        {
            _drawnArea = ShownArea;
        }

        public void SetNormalFrame(Frame frame)
        {
            Frame = frame;
            _normalFrame = frame;
        }

        public void SetHighlightedFrame(Frame frame)
        {
            _highlightedFrame = frame;
        }

        public void SetPressedFrame(Frame frame)
        {
            _pressedFrame = frame;
        }

        public void AddChild(Component child)
        {
            child.Parent = this;
            child.zIndex = zIndex + 1 + Children.Count;
            child.IsRoot = false;
            child.ComputeAbsoluteCoordinates();
            Children.Add(child);
        }

        public Bounds GetBounds()
        {
            return _bounds;
        }

        public Bounds GetAbsoluteBounds()
        {
            Bounds bounds = new Bounds(AbsoluteY, AbsoluteX, AbsoluteY + Height, AbsoluteX + Width);
            return bounds;
        }

        /// <summary>
        /// The component's off-screen canvas. Replaced by Resize and SetSize: ask again afterwards.
        /// </summary>
        public Canvas GetBuffer()
        {
            return Buffer;
        }

        public void ComputeAbsoluteCoordinates()
        {
            ComputeAbsoluteX();
            ComputeAbsoluteY();
        }

        public void ComputeAbsoluteX()
        {
            int absoluteX = 0;
            Component currentComponent = this;

            while (currentComponent != null)
            {
                absoluteX += currentComponent.X;

                if (currentComponent.IsRoot) break;

                currentComponent = currentComponent.Parent;
            }

            _absoluteX = absoluteX;

            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                child.ComputeAbsoluteX();
            }
        }

        public void ComputeAbsoluteY()
        {
            int absoluteY = 0;
            Component currentComponent = this;

            while (currentComponent != null)
            {
                absoluteY += currentComponent.Y;

                if (currentComponent.IsRoot) break;

                currentComponent = currentComponent.Parent;
            }

            _absoluteY = absoluteY;

            for (int i = 0; i < Children.Count; i++)
            {
                Component child = Children[i];
                child.ComputeAbsoluteY();
            }
        }

        #region Draw

        // Canvas throws on a null string, font or image; a null dereference is a fatal #PF in gen3,
        // so the wrappers skip the draw instead.

        public void Clear(Color color)
        {
            Buffer.Clear(color);
        }

        public void Clear()
        {
            Buffer.Clear(Color.LightGray);
        }

        public void DrawString(string str, Color color, int x, int y)
        {
            DrawString(str, Gui.Font, color, x, y);
        }

        public void DrawString(string str, Font font, Color color, int x, int y)
        {
            if (str != null && font != null)
            {
                TextDrawing.DrawString(Buffer, str, font, color, x, y);
            }
        }

        public void DrawChar(char c, Font font, int color, int x, int y)
        {
            if (font != null)
            {
                TextDrawing.DrawChar(Buffer, c, font, Color.FromArgb(color), x, y);
            }
        }

        public void DrawString(string str, int x, int y)
        {
            DrawString(str, Gui.Font, Color.Black, x, y);
        }

        public void DrawFilledRectangle(Color color, int xStart, int yStart, int width, int height)
        {
            Buffer.DrawFilledRectangle(color, xStart, yStart, width, height);
        }

        public void DrawLine(Color color, int xStart, int yStart, int xEnd, int yEnd)
        {
            Buffer.DrawLine(color, xStart, yStart, xEnd, yEnd);
        }

        public void DrawImage(Image image, int x, int y)
        {
            if (image != null)
            {
                Buffer.DrawImage(image, x, y);
            }
        }

        public void DrawFilledCircle(Color color, int x, int y, int radius)
        {
            Buffer.DrawFilledCircle(color, x, y, radius);
        }

        public void DrawGradient(Color color1, Color color2, int x, int y, int width, int height)
        {
            for (int i = 0; i < width; i++)
            {
                // Calculate the ratio of the current position relative to the total width
                float ratio = (float)i / width;

                // Interpolate the RGB values based on the ratio
                byte r = (byte)((color2.R - color1.R) * ratio + color1.R);
                byte g = (byte)((color2.G - color1.G) * ratio + color1.G);
                byte b = (byte)((color2.B - color1.B) * ratio + color1.B);

                Buffer.DrawFilledRectangle(Color.FromArgb(0xff, r, g, b), x + i, y, 1, height);
            }
        }

        #endregion

        public virtual void Dispose()
        {
            foreach (Component child in Children)
            {
                child.Dispose();
            }

            Components.Remove(this);
        }
    }
}
