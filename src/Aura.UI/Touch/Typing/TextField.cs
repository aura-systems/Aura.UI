// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Input;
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
    /// <para>
    /// A watch has no keyboard: a field shows what code gave it, and one that holds an address, a
    /// time, a date or a length of time has keys of its own under it (<see cref="Keys"/>).
    /// </para>
    /// </summary>
    public sealed partial class TextField : TouchComponent
    {
        /// <summary>The most characters a field holds.</summary>
        public const int MaxLength = 255;

        private const int CaretWidth = 3;
        private const int CaretGap = 3;

        private FieldKeys _keys = FieldKeys.None;
        private string _text = string.Empty;
        private string _hint = string.Empty;
        private string _before = string.Empty;
        private bool _editing = true;
        private bool _selected;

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
                    _bodyText.Text = text;
                    _smallText.Text = text;
                    _selected = false;
                    MarkDirty();
                }
            }
        }

        /// <summary>
        /// What the field holds when it is an address, a time, a date or a length of time: a watch
        /// then has keys for it under the field.
        /// </summary>
        public FieldKeys Keys
        {
            get => _keys;
            set
            {
                if (value != _keys)
                {
                    _keys = value;
                    MarkDirty();
                }
            }
        }

        /// <summary>Whether the field has keys under it.</summary>
        internal bool HasKeys => Style.IsWatch && _keys != FieldKeys.None;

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
        /// false, and a tap on the field starts it.
        /// </summary>
        public bool IsEditing
        {
            get => _editing;
            set
            {
                if (value != _editing)
                {
                    _editing = value;
                    _selected = false;
                    _before = _text;
                    MarkDirty();
                }
            }
        }

        public TextField(int x, int y, int width) : base(x, y, width, Style.IsWatch ? WatchHeight : PhoneHeight)
        {
        }

        /// <summary>
        /// Takes the keys typed since the last pass while the field edits, then the finger: a tap
        /// starts the editing. A dialog's field is updated only while its dialog is open.
        /// </summary>
        public override void Update()
        {
            TakeKeys();
            base.Update();
        }

        public override void Measure(int width)
        {
            MeasuredHeight = HasKeys ? WatchHeight + KeysGap + Keypad.Height : Height;
        }

        public override void Paint(Painter painter, int top)
        {
            if (Style.IsWatch)
            {
                PaintOnWatch(painter, top);
                return;
            }

            PaintOnPhone(painter, top);
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (Style.IsWatch)
            {
                return HasKeys ? Keypad.KeyAt(painter, top + WatchHeight + KeysGap, x, y) : NoItem;
            }

            int left = painter.CenterX - (painter.MaxWidth / 2);
            return y >= top && y < top + Height && x >= left && x < left + painter.MaxWidth ? 0 : NoItem;
        }

        /// <summary>On a watch, the finger lifted on a key. On a phone, on the field: the editing starts with the whole text selected, or goes on with the caret at its end.</summary>
        public override void Tap(int item)
        {
            if (Style.IsWatch)
            {
                char key = Keypad.CharacterOf(item, KeyedText.SeparatorOf(_keys));
                Text = key == Keypad.Erase ? KeyedText.Erase(_text, _keys) : KeyedText.Add(_text, key, _keys);
            }
            else if (!_editing)
            {
                IsEditing = true;
                _selected = _text.Length > 0;
            }
            else if (_selected)
            {
                _selected = false;
                MarkDirty();
            }
        }

        /// <summary>A finger that stays on the key that takes a character away takes them all.</summary>
        public override bool CanHold(int item)
        {
            return HasKeys && Keypad.CharacterOf(item, KeyedText.SeparatorOf(_keys)) == Keypad.Erase;
        }

        public override void Hold(int item)
        {
            Text = string.Empty;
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

        /// <summary>Takes the keys typed since the last pass, while the field edits.</summary>
        internal void TakeKeys()
        {
            while (_editing && KeyboardInput.TryGetKey(out KeyEvent key))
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

        /// <summary>Whether a key's character is one a text holds, as a text area takes it.</summary>
        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }
    }
}
