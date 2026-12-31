// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Drawing;
using Aura.UI.Input;
using Aura.UI.Touch;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Screens
{
    /// <summary>
    /// A watch's round panel that shows a <see cref="ScreenLayout"/>: its components in one column, which a
    /// finger scrolls as a whole. Give it a screen with <see cref="Show"/>, then call <see cref="Update"/>
    /// once a pass. A phone's screen has a bar at its top and one at its bottom; the panel has neither:
    /// <list type="bullet">
    /// <item>the time is at the top of the column, over the screen's title;</item>
    /// <item>Back is the screen pulled aside, from the panel's left edge to the right;</item>
    /// <item>a tap is a press and a release at the same place, however long the finger stays,
    /// but on what answers a finger that stays: there it is a hold after half a second. On a
    /// keyboard the finger slides from a key to another, and taps the one it lifts from;</item>
    /// <item>the wheel (<see cref="PointerManager.Wheel"/>), which is the watch's crown, scrolls the
    /// column. In a dialog that has numbers picked it turns the one outlined, and pressed it goes to
    /// the next, then on with what the dialog asks.</item>
    /// </list>
    /// What is outside the circle is painted over in each frame. The pointer's mark is drawn on
    /// the screen itself and goes past the circle near the edge: what no frame covers would stay.
    /// </summary>
    public sealed class WatchView : Component
    {
        /// <summary>The space above the first component and under the last one: the last can then reach the middle of the panel.</summary>
        private const int TopPadding = 22;
        private const int BottomPadding = 104;

        /// <summary>A screen that ends this far above the bottom of the panel stays where it is.</summary>
        private const int RestMargin = 56;

        /// <summary>The space above and under what a dialog holds, which sits in the middle when it is shorter than the panel.</summary>
        private const int DialogPadding = 44;

        /// <summary>The same for a dialog that has a keyboard, which is all on the panel.</summary>
        private const int KeyboardPadding = 30;

        /// <summary>A pull starts this close to the panel's left edge, and leaves the screen once it is this long.</summary>
        private const int EdgeWidth = 48;
        private const int BackDistance = 90;

        /// <summary>The mark that says how far the column is scrolled: its place from the panel's edge, its width, and half the height it spans.</summary>
        private const int MarkInset = 8;
        private const int MarkWidth = 4;
        private const int MarkReach = 70;
        private const int MinThumb = 18;

        /// <summary>How far the column scrolls for a notch of the wheel, which is a step of it.</summary>
        private const int NotchDistance = 40;

        /// <summary>What nears the top or the bottom of the panel fades over this height, while the column goes on that way.</summary>
        private const int FadeHeight = 52;

        /// <summary>What is shown, top to bottom.</summary>
        private readonly List<TouchComponent> _shown = [];
        private readonly Scroller _scroller = new();
        private readonly Painter _painter;
        private readonly RoundPanel _panel;
        private readonly int _size;

        /// <summary>The height of all that is shown, how far it can scroll, and where it starts when it is shorter than the panel.</summary>
        private int _contentHeight;
        private int _maxScroll;
        private int _offset;

        // The finger, from its press to its release.
        private bool _wasDown;
        private bool _tracking;
        private bool _dragging;
        private bool _pulling;
        private bool _held;
        private bool _fromEdge;
        private int _pressX;
        private int _pressY;
        private long _pressTime;
        private TouchComponent? _pressed;
        private int _pressedItem = TouchComponent.NoItem;

        /// <summary>The numbers the finger is on, null when it is on something else, and whether it turns one.</summary>
        private Picker? _picker;
        private bool _picking;

        /// <summary>How far the screen is pulled aside.</summary>
        private int _pull;

        /// <summary>The part of a pixel the wheel turned by and the column has not scrolled yet.</summary>
        private int _wheelRest;

        /// <summary>How far the column scrolled past its last step, and whether it made one in this pass.</summary>
        private int _stepRest;
        private bool _stepped;

        /// <summary>The screen shown, null before the first one.</summary>
        public ScreenLayout? Screen { get; private set; }

        /// <summary>
        /// Called after a pass in which the finger or the wheel, or what the finger threw, moved the
        /// screen by a step: the column by a notch of the wheel, or a number that is picked to
        /// another. Once a pass at most, however far it went. A watch that has a vibrator knocks
        /// there.
        /// </summary>
        public Action? Stepped { get; set; }

        /// <param name="outside">What the panel is outside its circle: transparent only when something behind it covers the screen.</param>
        public WatchView(int x, int y, int size, Color outside) : base(x, y, size, size)
        {
            _size = size;
            _panel = new RoundPanel(size, outside);
            _painter = Painter.Round(GetBuffer());
        }

        /// <summary>Shows a screen.</summary>
        public void Show(ScreenLayout screen)
        {
            ClearPressed();
            LiftPicker(Scroller.Now);
            _tracking = false;
            _dragging = false;
            _pulling = false;
            _pull = 0;
            _stepRest = 0;
            _scroller.Stop();
            Screen = screen;

            // A finger that is down already was for what was shown before: it is no press here.
            _wasDown = Gui.Pointer.IsLeftButtonDown;

            // Placed at once: the first frame of a screen is the screen.
            Place(screen);
            MarkDirty();
        }

        /// <summary>
        /// Reads the finger and the wheel, whose taps run the app's code, and moves what is shown.
        /// Call it once a pass while the view is shown.
        /// </summary>
        public override void Update()
        {
            ScreenLayout? screen = Screen;
            if (screen is null)
            {
                return;
            }

            long now = Scroller.Now;
            PointerManager pointer = Gui.Pointer;
            int x = pointer.X - AbsoluteX;
            int y = pointer.Y - AbsoluteY;
            bool down = pointer.IsLeftButtonDown;
            if (down && !_wasDown)
            {
                Press(screen, x, y, now);
            }
            else if (down && _tracking)
            {
                Track(screen, x, y, now);
            }
            else if (!down && _wasDown && _tracking)
            {
                Release(screen, now);
            }

            _wasDown = down;
            TakeWheel(screen, pointer, now);
            screen.OpenDialog?.Field?.Picker?.Pass(now);
            if (!down)
            {
                int step = _scroller.Glide(now);
                if (step != 0 && !ScrollBy(screen, step))
                {
                    _scroller.Stop();
                }
            }

            TellEnds(screen);
            Refresh();
            if (_stepped | screen.OpenDialog?.Field?.Picker?.TakeStep() == true)
            {
                _stepped = false;
                Stepped?.Invoke();
            }
        }

        /// <summary>
        /// Places the screen again when something of it changed. Call it after code that ran outside
        /// of <see cref="Update"/>.
        /// </summary>
        public void Refresh()
        {
            if (Screen is ScreenLayout screen && screen.IsChanged)
            {
                Place(screen);
                MarkDirty();
            }
        }

        /// <summary>Whether something of the view changed: it is then to be drawn again.</summary>
        public bool HasChanged()
        {
            return IsDirty() || ForceDirty;
        }

        public override void Draw()
        {
            Canvas canvas = GetBuffer();
            ScreenLayout? screen = Screen;
            bool lit = screen is not null && screen.IsLit;
            canvas.Clear(lit ? Theme.Accent.Color : Theme.Colors.Background);
            if (screen is not null)
            {
                // What is pulled aside follows the finger by half.
                _painter.CenterX = (_size / 2) + (_pull / 2);
                _painter.IsLit = lit;

                int scroll = screen.Scroll;
                for (int i = 0; i < _shown.Count; i++)
                {
                    TouchComponent component = _shown[i];
                    int top = _offset + component.Top - scroll;
                    if (component.MeasuredHeight > 0 && top + component.MeasuredHeight > 0 && top < _size)
                    {
                        component.Paint(_painter, top);
                    }
                }

                Fade(canvas, scroll);
                DrawScrollMark(canvas, scroll);
            }

            _panel.ClearOutside(canvas);
        }

        /// <summary>Tells a list when its last rows are less than a panel under what is shown.</summary>
        private void TellEnds(ScreenLayout screen)
        {
            for (int i = 0; i < _shown.Count && screen.OpenDialog is null; i++)
            {
                if (_shown[i] is ListBox list && _offset + list.Top + list.MeasuredHeight - screen.Scroll < _size * 2)
                {
                    list.TellEnd();
                    return;
                }
            }
        }

        /// <summary>
        /// Dims what is near the top of the panel while the column has more above, and what is
        /// near its bottom while it has more below: a row that comes in or goes out does it
        /// gradually, where the circle would cut it.
        /// </summary>
        private void Fade(Canvas canvas, int scroll)
        {
            int[]? pixels = canvas.GetBuffer();
            if (pixels is null)
            {
                return;
            }

            bool above = scroll > 0;
            bool below = scroll < _maxScroll;
            for (int i = 0; i < FadeHeight && (above || below); i++)
            {
                int level = i * 256 / FadeHeight;
                if (above)
                {
                    Dim(pixels, i, level);
                }

                if (below)
                {
                    Dim(pixels, _size - 1 - i, level);
                }
            }
        }

        /// <summary>Dims a row of the panel, inside the circle: 0 is black, 256 as it is.</summary>
        private void Dim(int[] pixels, int row, int level)
        {
            int half = _panel.HalfChord(row);
            int start = (row * _size) + (_size / 2) - half;
            int end = start + (half * 2);
            for (int i = start; i < end; i++)
            {
                int color = pixels[i];
                if ((color & 0x00FFFFFF) == 0)
                {
                    continue;
                }

                int red = (((color >> 16) & 0xFF) * level) >> 8;
                int green = (((color >> 8) & 0xFF) * level) >> 8;
                int blue = ((color & 0xFF) * level) >> 8;
                pixels[i] = unchecked((int)0xFF000000) | (red << 16) | (green << 8) | blue;
            }
        }

        /// <summary>Measures what is shown and puts it one under the other.</summary>
        private void Place(ScreenLayout screen)
        {
            screen.Collect(_shown);

            bool dialog = screen.OpenDialog is not null;
            int dialogPadding = screen.OpenDialog?.Field?.Keyboard is null ? DialogPadding : KeyboardPadding;
            int y = dialog ? dialogPadding : TopPadding;
            bool first = true;
            ListBox? asked = null;
            for (int i = 0; i < _shown.Count; i++)
            {
                TouchComponent component = _shown[i];
                component.Measure(_painter.MaxWidth);
                if (component.MeasuredHeight > 0 && !first)
                {
                    y += component.GapAbove;
                }

                component.Top = y;
                if (component.MeasuredHeight > 0)
                {
                    y += component.MeasuredHeight;
                    first = false;
                }

                if (component is ListBox list && list.RowToShow != TouchComponent.NoItem)
                {
                    asked = list;
                }
            }

            _contentHeight = y + (dialog ? dialogPadding : BottomPadding);

            // A screen whose last component is clear of the bottom of the circle as it is does not scroll.
            bool rests = !dialog && y <= _size - RestMargin;
            _maxScroll = rests ? 0 : Math.Max(0, _contentHeight - _size);
            _offset = dialog && _contentHeight < _size ? (_size - _contentHeight) / 2 : 0;

            if (asked is not null)
            {
                // In the middle of the panel, as far as the column scrolls.
                screen.Scroll = asked.Top + asked.MiddleOfRowToShow() - (_size / 2);
                asked.RowToShow = TouchComponent.NoItem;
            }

            screen.Scroll = Math.Clamp(screen.Scroll, 0, _maxScroll);
            KeepPressed(screen);
        }

        /// <summary>
        /// Once the screen was placed again, keeps what the finger is on when it is still under
        /// it, and lets go of it otherwise. A screen is placed again while a finger is down each
        /// time the app's code changes it, and when the minute changes: a tap is not lost to that.
        /// </summary>
        private void KeepPressed(ScreenLayout screen)
        {
            TouchComponent? pressed = _pressed;
            if (pressed is null)
            {
                return;
            }

            int top = _offset + pressed.Top - screen.Scroll;
            if (pressed.MeasuredHeight <= 0 || !_shown.Contains(pressed) || pressed.ItemAt(_painter, top, _pressX, _pressY) != _pressedItem)
            {
                ClearPressed();
            }
        }

        /// <summary>The wheel turned or was pressed: a dialog's numbers take it, and the column scrolls otherwise.</summary>
        private void TakeWheel(ScreenLayout screen, PointerManager pointer, long now)
        {
            if (pointer.Wheel != 0)
            {
                if (screen.OpenDialog?.Field?.Picker is Picker picker)
                {
                    picker.Turn(pointer.Wheel, now);
                }
                else
                {
                    _wheelRest += pointer.Wheel * NotchDistance;
                    int distance = _wheelRest / PointerManager.WheelNotch;
                    _wheelRest -= distance * PointerManager.WheelNotch;
                    _scroller.Stop();
                    if (ScrollBy(screen, distance))
                    {
                        // What the finger is on went from under it.
                        ClearPressed();
                    }
                }
            }

            if (pointer.IsWheelPressed)
            {
                screen.OpenDialog?.GoToNext();
            }
        }

        private void Press(ScreenLayout screen, int x, int y, long now)
        {
            _tracking = _panel.Contains(x, y);
            if (!_tracking)
            {
                return;
            }

            _pressX = x;
            _pressY = y;
            _pressTime = now;
            _dragging = false;
            _pulling = false;
            _held = false;
            _fromEdge = x - ((_size / 2) - _panel.HalfChord(y)) < EdgeWidth;
            _scroller.Press(y, now);

            int scroll = screen.Scroll;
            for (int i = 0; i < _shown.Count; i++)
            {
                TouchComponent component = _shown[i];
                int top = _offset + component.Top - scroll;
                if (component.MeasuredHeight <= 0 || y < top || y >= top + component.MeasuredHeight)
                {
                    continue;
                }

                int item = component.ItemAt(_painter, top, x, y);
                if (item != TouchComponent.NoItem)
                {
                    _pressed = component;
                    _pressedItem = item;
                    component.PressedItem = item;
                    MarkDirty();
                    if (component is TextField { Picker: Picker picker })
                    {
                        _picker = picker;
                        picker.Press(item, y, now);
                    }
                }

                return;
            }
        }

        private void Track(ScreenLayout screen, int x, int y, long now)
        {
            if (!_held && _pressed is TouchComponent sliding && sliding.Slides(_pressedItem))
            {
                Slide(screen, sliding, x, y, now);
                return;
            }

            int across = x - _pressX;
            int down = y - _pressY;
            Style style = Theme.Style;
            if (!_dragging && !_pulling)
            {
                if (_fromEdge && across > style.DragDistance && across > Math.Abs(down))
                {
                    _pulling = true;
                    ClearPressed();
                }
                else if (Math.Abs(down) > style.DragDistance)
                {
                    _dragging = true;
                    _picking = _picker is not null;
                    _picker?.StartDrag(y, now);
                    _scroller.StartDrag(y, now);
                    ClearPressed();
                }
                else if (!_held && _pressed is TouchComponent pressed && pressed.CanHold(_pressedItem) && now - _pressTime >= style.HoldMilliseconds)
                {
                    int item = _pressedItem;
                    _held = true;
                    ClearPressed();
                    pressed.Hold(item);
                }
            }

            if (_pulling)
            {
                int pull = Math.Max(0, across);
                if (pull != _pull)
                {
                    _pull = pull;
                    MarkDirty();
                }
            }
            else if (_picking)
            {
                _picker?.Drag(y, now);
            }
            else if (_dragging)
            {
                ScrollBy(screen, _scroller.Drag(y, now));
            }
        }

        /// <summary>The finger is on the keys of a component: the one under it is the one it types once it lifts, none between two of them.</summary>
        private void Slide(ScreenLayout screen, TouchComponent keys, int x, int y, long now)
        {
            _pressX = x;
            _pressY = y;
            int item = keys.ItemAt(_painter, _offset + keys.Top - screen.Scroll, x, y);
            if (item != _pressedItem)
            {
                _pressedItem = item;
                _pressTime = now;
                keys.PressedItem = item;
                MarkDirty();
            }
            else if (item != TouchComponent.NoItem && keys.CanHold(item) && now - _pressTime >= Theme.Style.HoldMilliseconds)
            {
                _held = true;
                ClearPressed();
                keys.Hold(item);
            }
        }

        private void Release(ScreenLayout screen, long now)
        {
            TouchComponent? pressed = _pressed;
            int item = _pressedItem;
            bool tapped = !_dragging && !_pulling && !_held;
            bool left = _pulling && _pull >= BackDistance;
            if (_dragging && !_picking)
            {
                _scroller.Lift(now);
            }

            LiftPicker(now);
            if (_pull != 0)
            {
                _pull = 0;
                MarkDirty();
            }

            ClearPressed();
            _tracking = false;
            _dragging = false;
            _pulling = false;

            if (left)
            {
                if (!screen.TakeBack())
                {
                    screen.Leave();
                }
            }
            else if (tapped && item != TouchComponent.NoItem)
            {
                pressed?.Tap(item);
            }
        }

        /// <summary>The finger left the numbers it was on, if it was on some.</summary>
        private void LiftPicker(long now)
        {
            _picker?.Lift(_picking, now);
            _picker = null;
            _picking = false;
        }

        /// <summary>Scrolls the column by that many pixels, as far as it goes.</summary>
        /// <returns>False when it was already at that end.</returns>
        private bool ScrollBy(ScreenLayout screen, int delta)
        {
            int target = Math.Clamp(screen.Scroll + delta, 0, _maxScroll);
            if (target == screen.Scroll)
            {
                return false;
            }

            _stepRest += target - screen.Scroll;
            _stepped |= Math.Abs(_stepRest) >= NotchDistance;
            _stepRest %= NotchDistance;
            screen.Scroll = target;
            MarkDirty();
            return true;
        }

        private void ClearPressed()
        {
            if (_pressed is null)
            {
                return;
            }

            _pressed.PressedItem = TouchComponent.NoItem;
            _pressed = null;
            _pressedItem = TouchComponent.NoItem;
            MarkDirty();
        }

        /// <summary>
        /// On the panel's right edge, along the circle: a line as long as the column, and on it a
        /// lighter part where the panel is. Nothing for a column that fits.
        /// </summary>
        private void DrawScrollMark(Canvas canvas, int scroll)
        {
            if (_maxScroll <= 0)
            {
                return;
            }

            int middle = _size / 2;
            int track = MarkReach * 2;
            int thumb = Math.Max(MinThumb, track * _size / _contentHeight);
            int thumbTop = middle - MarkReach + ((track - thumb) * scroll / _maxScroll);
            int radius = middle - MarkInset;
            ThemeColors colors = Theme.Colors;
            for (int row = middle - MarkReach; row < middle + MarkReach; row++)
            {
                float down = row + 0.5f - middle;
                int x = middle + (int)MathF.Sqrt((radius * radius) - (down * down)) - MarkWidth;
                bool onThumb = row >= thumbTop && row < thumbTop + thumb;
                canvas.DrawFilledRectangle(onThumb ? colors.DimText : colors.Surface, x, row, MarkWidth, 1);
            }
        }
    }
}
