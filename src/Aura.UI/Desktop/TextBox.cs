/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Text box class
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using Aura.UI.Components;
using Aura.UI.Input;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// Text input, on one line or several (Multiline). The arrows move the cursor through the text, a
    /// click places it, the view follows it, and on several lines scroll bars appear when the text is
    /// wider (at the bottom) or taller (on the right) than the box. Dragging the mouse, Shift with a
    /// move, a double click (a word) or Ctrl+A selects text: Ctrl+C and Ctrl+X copy it to the
    /// TextClipboard (not from a password), Ctrl+V types the text copied in its place. A right click
    /// opens the same as a menu.
    /// </summary>
    public partial class TextBox : Component
    {
        public Action Enter;
        public bool Multiline = false;
        public bool Password = false;

        // Space between the box's edges and the text.
        private const int TextPadding = 4;

        private const int _cursorBlinkInterval = 200;

        private string _text = "";

        // _text split at '\n' and its longest line, computed on demand (null and -1 when outdated).
        private string[] _lines;
        private int _longestLine = -1;

        private bool _isSelected = false;
        private bool _cursorVisible = true;
        private DateTime _lastCursorBlink = DateTime.Now;

        // Cut, Copy, Paste, Select all; made on the first right click.
        private EditMenu _menu;

        public TextBox(int x, int y, int width, int height, string text = "") : base(x, y, width, height)
        {
            SetNormalFrame(Gui.Skin.GetFrame("input.normal"));
            SetHighlightedFrame(Gui.Skin.GetFrame("input.highlighted"));

            _horizontalRail = Gui.Skin.GetFrame("rail.horizontal");
            _horizontalThumb = Gui.Skin.GetFrame("slider.horizontal.normal");
            _horizontalThumbHighlighted = Gui.Skin.GetFrame("slider.horizontal.highlighted");
            _horizontalThumbPressed = Gui.Skin.GetFrame("slider.horizontal.depressed");
            _verticalRail = Gui.Skin.GetFrame("rail.vertical");
            _verticalThumb = Gui.Skin.GetFrame("slider.vertical.normal");
            _verticalThumbHighlighted = Gui.Skin.GetFrame("slider.vertical.highlighted");
            _verticalThumbPressed = Gui.Skin.GetFrame("slider.vertical.depressed");

            Text = text;
        }

        /// <summary>
        /// The text, lines separated by '\n' (never null).
        /// </summary>
        public string Text
        {
            get
            {
                return _text;
            }
            set
            {
                _text = value ?? "";
                _lines = null;
                _longestLine = -1;

                // A shorter text set while the box has the keys (an app's code on Enter): the next key
                // types at its end rather than past it.
                if (!Multiline && _cursorPosition > _text.Length)
                {
                    _cursorPosition = _text.Length;
                }

                // A new text has nothing selected.
                CollapseSelection();
            }
        }

        #region Geometry

        private string[] Lines
        {
            get
            {
                if (_lines == null)
                {
                    _lines = _text.Split('\n');
                }

                return _lines;
            }
        }

        private int LongestLine
        {
            get
            {
                if (_longestLine < 0)
                {
                    _longestLine = 0;

                    foreach (string line in Lines)
                    {
                        _longestLine = Math.Max(_longestLine, line.Length);
                    }
                }

                return _longestLine;
            }
        }

        #endregion

        public override void Dispose()
        {
            if (_menu != null)
            {
                _menu.CloseMenu();
                _menu.Dispose();
                _menu = null;
                ContextMenu = null;
            }

            base.Dispose();
        }

        public void Update(KeyEvent keyEvent)
        {
            base.Update();
            UpdateScrollBar();
            UpdateSelection();

            if (_isSelected)
            {
                if (keyEvent != null)
                {
                    HandleKey(keyEvent);
                }

                BlinkCursor();
            }
        }

        public override void Update()
        {
            base.Update();
            UpdateScrollBar();
            UpdateSelection();

            if (_isSelected)
            {
                KeyEvent keyEvent = null;

                while (KeyboardInput.TryGetKey(out keyEvent))
                {
                    HandleKey(keyEvent);
                }

                BlinkCursor();
            }
        }

        public void UpdateNoGetKey()
        {
            base.Update();
            UpdateScrollBar();
            UpdateSelection();

            if (_isSelected)
            {
                BlinkCursor();
            }
        }

        private void BlinkCursor()
        {
            if ((DateTime.Now - _lastCursorBlink).TotalMilliseconds > _cursorBlinkInterval)
            {
                _cursorVisible = !_cursorVisible;
                _lastCursorBlink = DateTime.Now;

                MarkDirty();
            }
        }

        #region Selection

        #endregion

        public void SetSelected(bool selected)
        {
            _isSelected = selected;
            _cursorVisible = selected;
            MarkDirty();
        }

        /// <summary>
        /// Gives the text box the keys, as a click on it does; a single line one puts its cursor at the
        /// end of its text.
        /// </summary>
        public void Focus()
        {
            TextBox focused = Gui.Pointer.FocusedComponent as TextBox;

            if (focused != null && focused != this)
            {
                focused.SetSelected(false);
            }

            SetSelected(true);
            Gui.Pointer.FocusedComponent = this;
            _preferredColumn = -1;

            if (!Multiline)
            {
                _cursorPosition = _text.Length;
                AdjustScrollOffsetToEnd();
            }

            CollapseSelection();
        }
    }
}
