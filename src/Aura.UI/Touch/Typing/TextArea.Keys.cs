// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Input;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Touch
{
    /// <summary>The keys typed in the text, on a phone.</summary>
    public sealed partial class TextArea
    {
        /// <summary>How many spaces the Tab key types.</summary>
        private const int TabSpaces = 4;

        /// <summary>Takes the keys typed since the last pass, the keyboard's first.</summary>
        private void TakeKeys()
        {
            string before = _text;
            int caret = _caretIndex;
            while (KeyboardInput.TryGetKey(out KeyEvent key))
            {
                // A key that moves along the lines needs them cut as the text is now.
                if (!ReferenceEquals(before, _text) && key.Key is Key.UpArrow or Key.DownArrow or Key.PageUp or Key.PageDown or Key.Home or Key.End)
                {
                    _changed = true;
                    before = _text;
                    Wrap();
                }

                switch (key.Key)
                {
                    case Key.Backspace:
                        if (_caretIndex > 0)
                        {
                            _text = _text.Remove(_caretIndex - 1, 1);
                            _caretIndex--;
                        }

                        _goalX = -1;
                        break;
                    case Key.Delete:
                        if (_caretIndex < _text.Length)
                        {
                            _text = _text.Remove(_caretIndex, 1);
                        }

                        _goalX = -1;
                        break;
                    case Key.Enter:
                    case Key.NumEnter:
                        Insert("\n");
                        break;
                    case Key.Tab:
                        Insert(new string(' ', TabSpaces));
                        break;
                    case Key.LeftArrow:
                        _caretIndex = Math.Max(0, _caretIndex - 1);
                        _goalX = -1;
                        break;
                    case Key.RightArrow:
                        _caretIndex = Math.Min(_text.Length, _caretIndex + 1);
                        _goalX = -1;
                        break;
                    case Key.UpArrow:
                        MoveLines(-1);
                        break;
                    case Key.DownArrow:
                        MoveLines(1);
                        break;
                    case Key.PageUp:
                        MoveLines(-Math.Max(1, (Height - (Padding * 2)) / LineHeight));
                        break;
                    case Key.PageDown:
                        MoveLines(Math.Max(1, (Height - (Padding * 2)) / LineHeight));
                        break;
                    case Key.Home:
                        _caretIndex = _starts[LineOf(_caretIndex)];
                        _goalX = -1;
                        break;
                    case Key.End:
                        _caretIndex = LineEnd(LineOf(_caretIndex));
                        _goalX = -1;
                        break;
                    default:
                        if (IsTyped(key.KeyChar))
                        {
                            Insert(key.KeyChar.ToString());
                        }

                        break;
                }
            }

            if (!ReferenceEquals(before, _text))
            {
                _changed = true;
                Wrap();
            }

            if (_changed || caret != _caretIndex)
            {
                ShiftAtLineStart();
                ShowCaret();
                MarkDirty();
            }
        }

        /// <summary>
        /// A line starts with a capital: Shift is on while the caret is at the start of a line,
        /// whichever keyboard moved it there.
        /// </summary>
        private void ShiftAtLineStart()
        {
            if (Keyboard is not null)
            {
                Keyboard.IsShifted = _caretIndex == 0 || _text[_caretIndex - 1] == '\n';
            }
        }

        /// <summary>Puts a text at the caret, as far as the area has room, and the caret after it.</summary>
        private void Insert(string typed)
        {
            int room = MaxLength - _text.Length;
            if (room <= 0)
            {
                return;
            }

            string text = typed.Length > room ? typed.Substring(0, room) : typed;
            _text = _text.Insert(_caretIndex, text);
            _caretIndex += text.Length;
            _goalX = -1;
        }

        /// <summary>Whether a key's character is one a text holds, as a field takes it.</summary>
        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }
    }
}
