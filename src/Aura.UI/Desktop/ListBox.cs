/*
* PROJECT:          Aura Operating System Development
* CONTENT:          List box class
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using System.Collections.Generic;
using Aura.UI.Components;
using Aura.UI.Input;
using Cosmos.Kernel.System.Graphics;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// A list of text rows, each with an optional 16 x 16 icon before it, one of which can be
    /// selected: a click on a row selects it and calls SelectionChanged. A click also gives the box the
    /// keys (as a text box takes them, or Focus): while its window is focused, the up and down arrows,
    /// Home, End, Page Up and Page Down move the selection the same way. Enter, or a double click on
    /// a row, calls Activated; the other keys go to the window's owner (IKeyOwner.HandleKey). Once the rows
    /// outgrow the box, a vertical scroll bar on the right scrolls through them. A row longer than the
    /// box is cut.
    /// </summary>
    public partial class ListBox : Component
    {
        // Space left of a row's text, or of its icon.
        private const int TextPadding = 4;

        // The rows' icons, and the space between an icon and its text.
        private const int IconSize = 16;
        private const int IconSpacing = 4;

        public List<string> Items = new List<string>();
        public Action SelectionChanged;

        /// <summary>
        /// Enter, or a double click on a row: the selected row is opened.
        /// </summary>
        public Action Activated;

        // The icon of each row of Items, null for none (AddItem keeps both in step).
        private readonly List<Bitmap> _icons = new List<Bitmap>();

        // The row the last click was on, -1 for none, and when (Environment.TickCount64): a second
        // click on it soon after is a double click.
        private int _clickedIndex = -1;
        private long _clickedAt;

        // As MouseManager's.
        private const long DoubleClickTime = 500;

        private int _selectedIndex = -1;

        public ListBox(int x, int y, int width, int height) : base(x, y, width, height)
        {
            SetNormalFrame(Gui.Skin.GetFrame("list"));

            _rail = Gui.Skin.GetFrame("rail.vertical");
            _thumb = Gui.Skin.GetFrame("slider.vertical.normal");
            _thumbHighlighted = Gui.Skin.GetFrame("slider.vertical.highlighted");
            _thumbPressed = Gui.Skin.GetFrame("slider.vertical.depressed");
        }

        /// <summary>
        /// Index of the selected row in Items, -1 when none. Setting it scrolls the row into view and
        /// does not call SelectionChanged.
        /// </summary>
        public int SelectedIndex
        {
            get
            {
                return _selectedIndex;
            }
            set
            {
                _selectedIndex = (value >= 0 && value < Items.Count) ? value : -1;
                ScrollIntoView(_selectedIndex);
                MarkDirty();
            }
        }

        /// <summary>
        /// The selected row, null when none.
        /// </summary>
        public string SelectedItem
        {
            get
            {
                return _selectedIndex >= 0 ? Items[_selectedIndex] : null;
            }
        }

        /// <param name="icon">Drawn before the text, null for none. Once a row has one, the texts of
        /// all the rows start after the place of an icon, aligned.</param>
        public void AddItem(string item, Bitmap icon = null)
        {
            Items.Add(item ?? "");
            _icons.Add(icon);
            MarkDirty();
        }

        /// <summary>
        /// Removes every row: nothing is selected, the view goes back to the top.
        /// </summary>
        public void ClearItems()
        {
            Items.Clear();
            _icons.Clear();
            _selectedIndex = -1;
            _clickedIndex = -1;
            _top = 0;
            MarkDirty();
        }

        #region Geometry (box coordinates)

        // The rows are inside the list frame's 1-pixel border.
        private static int RowHeight => Gui.Font.Height + 2;

        private bool HasIcons
        {
            get
            {
                for (int i = 0; i < _icons.Count; i++)
                {
                    if (_icons[i] != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private int TextAreaWidth => HasScrollBar ? Width - 1 - ScrollBarSize : Width - 1;

        #endregion

        public override void HandleLeftClick()
        {
            // Closes an open menu, as a click anywhere else does.
            base.HandleLeftClick();

            Focus();
            _clickedIndex = -1;

            int x = Gui.Pointer.X - AbsoluteX;
            int y = Gui.Pointer.Y - AbsoluteY;

            // On the rail: drag the thumb, brought under the mouse when the press is beside it.
            if (HasScrollBar && x >= BarX)
            {
                bool onThumb = y >= ThumbY && y < ThumbY + ThumbHeight;
                _scrollGrab = onThumb ? y - ThumbY : ThumbHeight / 2;
                _dragging = true;
                ScrollToThumb(y - _scrollGrab);
                MarkDirty();
                return;
            }

            int row = (y - 1) / RowHeight;

            if (y < 1 || row >= VisibleRows)
            {
                return;
            }

            int index = _top + row;

            if (index >= Items.Count)
            {
                return;
            }

            _clickedIndex = index;
            _clickedAt = Environment.TickCount64;

            if (index != _selectedIndex)
            {
                Select(index);
            }
        }

        /// <summary>
        /// A second click on the row the first one selected activates it; anywhere else, it is a click.
        /// </summary>
        public override void HandleLeftDoubleClick()
        {
            // The first click may have been elsewhere: MouseManager times any two clicks.
            int clicked = Environment.TickCount64 - _clickedAt <= DoubleClickTime ? _clickedIndex : -1;

            HandleLeftClick();

            if (clicked >= 0 && _clickedIndex == clicked && clicked == _selectedIndex)
            {
                // A third quick click selects again rather than opening twice.
                _clickedIndex = -1;
                Activate();
            }
        }

        /// <summary>
        /// Calls Activated, when a row is selected.
        /// </summary>
        private void Activate()
        {
            // GEN3-GAP(null-deref): invoking a null delegate halts the kernel.
            if (_selectedIndex >= 0 && Activated != null)
            {
                Activated();
            }
        }

        /// <summary>
        /// Selects the row at that index, scrolled into view, and calls SelectionChanged.
        /// </summary>
        private void Select(int index)
        {
            SelectedIndex = index;

            // GEN3-GAP(null-deref): invoking a null delegate halts the kernel.
            if (SelectionChanged != null)
            {
                SelectionChanged();
            }
        }

        /// <summary>
        /// Reads the keys while the box has them, drags the thumb while the button pressed on the rail
        /// is down, and highlights the thumb under the mouse. The box itself does not change with the
        /// mouse.
        /// </summary>
        public override void Update()
        {
            IKeyOwner owner = KeysOwner();

            if (owner != null)
            {
                ReadKeys(owner);
            }

            if (!HasScrollBar || !Gui.Pointer.IsLeftButtonDown)
            {
                _dragging = false;
            }

            if (!HasScrollBar)
            {
                return;
            }

            if (_dragging)
            {
                ScrollToThumb(Gui.Pointer.Y - AbsoluteY - _scrollGrab);
            }

            if (GetThumbFrame() != _drawnThumb)
            {
                MarkDirty();
            }
        }

        /// <summary>
        /// The selected row keeps its place in view when the box gets smaller.
        /// </summary>
        public override void SetSize(int width, int height)
        {
            base.SetSize(width, height);
            ScrollIntoView(_selectedIndex);
        }

        public override void Draw()
        {
            base.Draw();

            // Rows may have gone, or the box grown, under the view.
            _top = Math.Max(0, Math.Min(_top, MaxTop));

            int rowWidth = TextAreaWidth - 1;
            bool icons = HasIcons;
            int textX = icons ? TextPadding + IconSize + IconSpacing : TextPadding;
            int columns = Math.Max(0, (rowWidth - textX) / Gui.Font.Width);

            for (int row = 0; row < VisibleRows && _top + row < Items.Count; row++)
            {
                int index = _top + row;
                int y = 1 + row * RowHeight;
                bool selected = index == _selectedIndex;

                if (selected)
                {
                    DrawFilledRectangle(DesktopColors.Selection, 1, y, rowWidth, RowHeight);
                }

                Bitmap icon = index < _icons.Count ? _icons[index] : null;

                if (icon != null)
                {
                    DrawImage(icon, TextPadding, y + (RowHeight - (int)icon.Height) / 2);
                }

                string text = Items[index];

                if (text.Length > columns)
                {
                    text = text.Substring(0, columns);
                }

                DrawString(text, Gui.Font, selected ? DesktopColors.White : DesktopColors.Black, textX, y + 1);
            }

            if (HasScrollBar)
            {
                _drawnThumb = GetThumbFrame();

                DrawFrame(_rail, BarX, BarY, ScrollBarSize, BarHeight);
                DrawFrame(_drawnThumb, BarX, ThumbY, ScrollBarSize, ThumbHeight);
            }
        }
    }
}
