/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Text box: the keys
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

using System;
using System.Text;
using Aura.UI.Input;
using Cosmos.Kernel.System.Input;

namespace Aura.UI.Desktop
{
    /// <summary>
    /// The keys: what is typed, the arrows, and the shortcuts of the clipboard.
    /// </summary>
    public partial class TextBox
    {
        private void HandleKey(KeyEvent keyEvent)
        {
            // The app may have changed Text under the cursor.
            ClampCursor();

            if (HandleShortcut(keyEvent))
            {
                _preferredColumn = -1;
                ScrollToCursor();
                return;
            }

            // A move with Shift held selects the text it goes over.
            bool extend = KeyboardInput.IsShiftHeld(keyEvent);

            switch (keyEvent.Key)
            {
                case Key.Backspace:
                    HandleBackspace();
                    break;
                case Key.Delete:
                    HandleDelete();
                    break;
                case Key.Enter:
                    HandleEnter();
                    break;
                case Key.LeftArrow:
                    HandleLeftArrow(extend);
                    break;
                case Key.RightArrow:
                    HandleRightArrow(extend);
                    break;
                case Key.UpArrow:
                    HandleUpArrow(extend);
                    break;
                case Key.DownArrow:
                    HandleDownArrow(extend);
                    break;
                case Key.Home:
                    MoveCursor(_linePosition, 0, extend);
                    break;
                case Key.End:
                    MoveCursor(_linePosition, Multiline ? Lines[_linePosition].Length : _text.Length, extend);
                    break;
                default:
                    HandleDefaultKey(keyEvent);
                    break;
            }

            if (keyEvent.Key != Key.UpArrow && keyEvent.Key != Key.DownArrow)
            {
                _preferredColumn = -1;
            }

            ScrollToCursor();
        }

        /// <summary>
        /// Ctrl+A selects all the text, Ctrl+C copies the selection, Ctrl+X cuts it, and Ctrl+V types
        /// the copied text in its place. A password is neither copied nor cut.
        /// </summary>
        /// <returns>False for another key.</returns>
        private bool HandleShortcut(KeyEvent keyEvent)
        {
            if (KeyboardInput.IsShortcut(keyEvent, Key.A))
            {
                SelectAll();
            }
            else if (KeyboardInput.IsShortcut(keyEvent, Key.C))
            {
                Copy();
            }
            else if (KeyboardInput.IsShortcut(keyEvent, Key.X))
            {
                Cut();
            }
            else if (KeyboardInput.IsShortcut(keyEvent, Key.V))
            {
                Paste();
            }
            else
            {
                return false;
            }

            return true;
        }

        // A password is neither copied nor cut.
        private bool CanCopy() => HasSelection && !Password;

        private bool CanPaste() => Pastable(TextClipboard.Text).Length > 0;

        private void Copy()
        {
            if (CanCopy())
            {
                TextClipboard.Copy(SelectedText);
            }
        }

        private void Cut()
        {
            if (CanCopy())
            {
                TextClipboard.Copy(SelectedText);
                ReplaceSelection("");
            }
        }

        private void Paste()
        {
            string text = Pastable(TextClipboard.Text);

            if (text.Length > 0)
            {
                ReplaceSelection(text);
            }
        }

        /// <summary>
        /// What a paste types: the characters a key types, a tab as four spaces, and the line breaks,
        /// as spaces on one line.
        /// </summary>
        private string Pastable(string text)
        {
            if (text == null)
            {
                return "";
            }

            StringBuilder pasted = new StringBuilder(text.Length);

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                if (c == '\r' || c == '\n')
                {
                    // "\r\n" is one line break.
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }

                    pasted.Append(Multiline ? '\n' : ' ');
                }
                else if (c == '\t')
                {
                    pasted.Append("    ");
                }
                else if (IsTyped(c))
                {
                    pasted.Append(c);
                }
            }

            return pasted.ToString();
        }

        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }

        private void HandleLeftArrow(bool extend)
        {
            int start, end;
            GetSelection(out start, out end);

            // Without Shift, a selection leaves the cursor at its start.
            MoveToIndex(!extend && start != end ? start : Math.Max(0, CursorIndex - 1), extend);
        }

        private void HandleRightArrow(bool extend)
        {
            int start, end;
            GetSelection(out start, out end);

            MoveToIndex(!extend && start != end ? end : Math.Min(_text.Length, CursorIndex + 1), extend);
        }

        private void HandleUpArrow(bool extend)
        {
            if (Multiline && _linePosition > 0)
            {
                MoveToLine(_linePosition - 1, extend);
            }
        }

        private void HandleDownArrow(bool extend)
        {
            if (Multiline && _linePosition < Lines.Length - 1)
            {
                MoveToLine(_linePosition + 1, extend);
            }
        }

        private void HandleBackspace()
        {
            int index = CursorIndex;

            if (HasSelection)
            {
                ReplaceSelection("");
            }
            else if (index > 0)
            {
                // At a line's start, it joins the line to the one above.
                Text = _text.Remove(index - 1, 1);
                MoveToIndex(index - 1, false);
            }
        }

        private void HandleDelete()
        {
            int index = CursorIndex;

            if (HasSelection)
            {
                ReplaceSelection("");
            }
            else if (index < _text.Length)
            {
                Text = _text.Remove(index, 1);
                MoveToIndex(index, false);
            }
        }

        private void HandleEnter()
        {
            if (Multiline)
            {
                ReplaceSelection("\n");
            }
            else
            {
                Enter?.Invoke();
                MarkDirty();
            }
        }

        private void HandleDefaultKey(KeyEvent keyEvent)
        {
            if (IsTyped(keyEvent.KeyChar))
            {
                ReplaceSelection(keyEvent.KeyChar.ToString());
            }
        }
    }
}
