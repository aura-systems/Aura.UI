// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Components;
using Aura.UI.Skin;
using Cosmos.Kernel.System.Graphics.Fonts;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Touch
{
    /// <summary>
    /// One line of text a keyboard types in: the keyboard on the screen, or one on the dock. A
    /// character goes after the last one and Backspace takes the last one away. A text longer
    /// than the field shows its end while the field edits, and its start otherwise.
    /// <para>
    /// A dialog's field edits as long as the dialog is open. A field on a screen edits once a tap
    /// lands on it, with its whole text selected, as an address bar has it: a key typed then
    /// replaces the text, Backspace empties it, and a second tap keeps it and puts the caret at
    /// its end. The host shows a keyboard on the screen while <see cref="IsEditing"/> is true, and
    /// ends the editing: it keeps what was typed (Enter), or <see cref="Cancel"/> gives back the
    /// text the field held before (Back, a tap elsewhere).
    /// </para>
    /// </summary>
    public sealed class TextField : Component
    {
        public const int FieldHeight = 72;

        /// <summary>The most characters a field holds.</summary>
        public const int MaxLength = 255;

        private const int Padding = 20;
        private const int CaretWidth = 3;
        private const int CaretGap = 3;

        /// <summary>How far the selection reaches beyond the text, above, below and on each side.</summary>
        private const int SelectionMargin = 4;

        private readonly Frame _editingFrame;
        private readonly Frame _caret;

        /// <summary>
        /// The frames of a field on a screen, at rest and behind a selected text: asked of the skin
        /// once the field is set to rest, so a dialog's field asks for none, as before them.
        /// </summary>
        private Frame? _idleFrame;
        private Frame? _selection;
        private string _text = string.Empty;
        private string _hint = string.Empty;
        private string _before = string.Empty;
        private bool _editing = true;
        private bool _selected;
        private bool _held;

        /// <summary>Called when Enter is typed in the field.</summary>
        public Action? Enter { get; set; }

        /// <summary>What the field holds. A text longer than a field holds is cut.</summary>
        public string Text
        {
            get => _text;
            set
            {
                string text = value.Length > MaxLength ? value.Substring(0, MaxLength) : value;
                if (text != _text)
                {
                    _text = text;
                    _selected = false;
                    MarkDirty();
                }
            }
        }

        /// <summary>What the field says, dimmed, while it holds nothing: what it is for.</summary>
        public string Hint
        {
            get => _hint;
            set
            {
                if (value != _hint)
                {
                    _hint = value;
                    MarkDirty();
                }
            }
        }

        /// <summary>
        /// Whether the field takes the keys: its caret shows, and the host shows a keyboard. A
        /// field is created editing, as a dialog's is; a host that puts one on a screen sets it to
        /// false, and a tap on the field starts it. A field set to rest asks the skin for
        /// "input.idle" and "input.selection".
        /// </summary>
        public bool IsEditing
        {
            get => _editing;
            set
            {
                if (value != _editing)
                {
                    if (!value)
                    {
                        _idleFrame ??= TouchSkin.GetFrame("input.idle");
                        _selection ??= TouchSkin.GetFrame("input.selection");
                    }

                    _editing = value;
                    _selected = false;
                    _before = _text;
                    MarkDirty();
                }
            }
        }

        public TextField(int x, int y, int width) : base(x, y, width, FieldHeight)
        {
            _editingFrame = TouchSkin.GetFrame("input.normal");
            _caret = TouchSkin.GetFrame("cursor.caret");
            SetNormalFrame(_editingFrame);
        }

        /// <summary>
        /// Takes the keys typed since the last pass while the field edits, then the finger: a tap
        /// starts the editing. A dialog's field is updated only while its dialog is open.
        /// </summary>
        public override void Update()
        {
            if (_editing)
            {
                TakeKeys();
            }

            PointerManager pointer = Gui.Pointer;
            if (pointer.IsLeftPressOn(this))
            {
                _held = true;
            }
            else if (_held && !pointer.IsLeftButtonDown)
            {
                // A tap is the release seen on the field. A field hidden while the finger was down
                // comes back with the button already up: that one is not a tap.
                _held = false;
                if (pointer.IsLeftButtonReleased && IsInside(pointer.X, pointer.Y))
                {
                    Tap();
                }
            }
        }

        public override void Draw()
        {
            Clear(Color.Transparent);
            DrawFrame(_editing ? _editingFrame : _idleFrame!, 0, 0, Width, Height);

            Font font = Gui.Font;
            int textY = (Height - font.Height) / 2;
            int room = Width - (Padding * 2) - CaretGap - CaretWidth;
            if (_text.Length == 0)
            {
                // The mark where the next character goes, then the hint, as much of it as the
                // field has room for.
                int hintX = Padding;
                if (_editing)
                {
                    DrawFrame(_caret, Padding + CaretGap, textY, CaretWidth, font.Height);
                    hintX += (CaretGap * 2) + CaretWidth;
                }

                DrawRun(_hint, 0, Fit(_hint, room, font), font, TouchSkin.DimTextColor.ToArgb(), hintX, textY);
                return;
            }

            // While the field edits, the end of the text, as many characters as the field has
            // room for before the mark; at rest, its start.
            int first = 0;
            int last = _text.Length;
            if (_editing)
            {
                int used = 0;
                first = _text.Length;
                while (first > 0 && used + font.GetAdvance(_text[first - 1]) <= room)
                {
                    first--;
                    used += font.GetAdvance(_text[first]);
                }
            }
            else
            {
                last = Fit(_text, room, font);
            }

            int width = 0;
            for (int i = first; i < last; i++)
            {
                width += font.GetAdvance(_text[i]);
            }

            if (_selected)
            {
                DrawFrame(_selection!, Padding - SelectionMargin, textY - SelectionMargin, width + (SelectionMargin * 2), font.Height + (SelectionMargin * 2));
            }

            DrawRun(_text, first, last, font, TouchSkin.TextColor.ToArgb(), Padding, textY);
            if (_editing && !_selected)
            {
                DrawFrame(_caret, Padding + width + CaretGap, textY, CaretWidth, font.Height);
            }
        }

        /// <summary>Ends the editing and gives back the text the field held when it started.</summary>
        public void Cancel()
        {
            if (_editing)
            {
                Text = _before;
                IsEditing = false;
            }
        }

        /// <summary>A tap starts the editing with the whole text selected, or keeps it and puts the caret at its end.</summary>
        private void Tap()
        {
            if (_editing)
            {
                if (_selected)
                {
                    _selected = false;
                    MarkDirty();
                }

                return;
            }

            IsEditing = true;
            _selected = _text.Length > 0;
        }

        private void TakeKeys()
        {
            while (KeyboardInput.TryGetKey(out KeyEvent key))
            {
                switch (key.Key)
                {
                    case Key.Backspace:
                        if (_selected)
                        {
                            Text = string.Empty;
                        }
                        else if (_text.Length > 0)
                        {
                            Text = _text.Substring(0, _text.Length - 1);
                        }

                        break;
                    case Key.Enter:
                    case Key.NumEnter:
                        Enter?.Invoke();
                        break;
                    default:
                        if (IsTyped(key.KeyChar))
                        {
                            // A key typed over the selection replaces the text.
                            string text = _selected ? string.Empty : _text;
                            if (text.Length < MaxLength)
                            {
                                Text = text + key.KeyChar;
                            }
                        }

                        break;
                }
            }
        }

        /// <summary>How many of a text's first characters fit in the room.</summary>
        private static int Fit(string text, int room, Font font)
        {
            int used = 0;
            int count = 0;
            while (count < text.Length && used + font.GetAdvance(text[count]) <= room)
            {
                used += font.GetAdvance(text[count]);
                count++;
            }

            return count;
        }

        private void DrawRun(string text, int first, int last, Font font, int argb, int x, int y)
        {
            for (int i = first; i < last; i++)
            {
                DrawChar(text[i], font, argb, x, y);
                x += font.GetAdvance(text[i]);
            }
        }

        /// <summary>Whether a key's character is one a text holds, as the UI kit's text box takes it.</summary>
        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }
    }
}
