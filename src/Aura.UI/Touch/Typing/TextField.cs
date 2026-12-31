// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Input;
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
    /// <para>
    /// On a watch a field shows what code gave it. One that holds an address or a password has keys
    /// of its own under it, and one that holds a time, a date or a length of time is a picker, whose
    /// numbers the wheel and the finger turn (<see cref="Keys"/>).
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
                    StartPicker();
                    MarkDirty();
                }
            }
        }

        /// <summary>
        /// What the field holds when it is an address, a password, a time, a date or a length of time:
        /// a watch then has keys under the field for the first two, and has the numbers of the others picked. A
        /// picker starts on the numbers of the field's text, or on those of its hint when it has no
        /// text, and what it shows is the text once the dialog is accepted, turned or not.
        /// </summary>
        public FieldKeys Keys
        {
            get => _keys;
            set
            {
                if (value != _keys)
                {
                    _keys = value;
                    Picker = Style.IsWatch && Picker.Picks(value) ? new Picker(value, TakePicked) : null;
                    Keyboard = Style.IsWatch && value == FieldKeys.Password ? new SmallKeyboard() : null;
                    StartPicker();
                    MarkDirty();
                }
            }
        }

        /// <summary>Whether the field has the keys of an address under it.</summary>
        internal bool HasKeys => Style.IsWatch && _keys == FieldKeys.Address;

        /// <summary>On a watch, the keyboard under a field that holds a password, null for any other.</summary>
        internal SmallKeyboard? Keyboard { get; private set; }

        /// <summary>On a watch, the numbers of the field when it holds some to pick, null otherwise.</summary>
        internal Picker? Picker { get; private set; }

        /// <summary>What the field says, dimmed, while it holds nothing: what it is for.</summary>
        public string Hint
        {
            get => _hint;
            set
            {
                if (value != _hint)
                {
                    _hint = value;
                    _hintText.Text = value;
                    if (_text.Length == 0)
                    {
                        StartPicker();
                    }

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
            MeasuredHeight = Picker is not null ? Picker.Height
                : Keyboard is not null ? KeyboardTop + SmallKeyboard.Height
                : HasKeys ? WatchHeight + KeysGap + Keypad.Height
                : Height;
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
                return Picker is not null ? Picker.ItemAt(painter, top, x, y)
                    : Keyboard is not null ? Keyboard.KeyAt(painter, top + KeyboardTop, x, y)
                    : HasKeys ? Keypad.KeyAt(painter, top + WatchHeight + KeysGap, x, y)
                    : NoItem;
            }

            int left = painter.CenterX - (painter.MaxWidth / 2);
            return y >= top && y < top + Height && x >= left && x < left + painter.MaxWidth ? 0 : NoItem;
        }

        /// <summary>On a watch, the finger lifted on a number or on a key. On a phone, on the field: the editing starts with the whole text selected, or goes on with the caret at its end.</summary>
        public override void Tap(int item)
        {
            if (Picker is not null)
            {
                Picker.Tap(item);
            }
            else if (Keyboard is not null)
            {
                // A key that types nothing changes the keys.
                Text = Keyboard.Type(_text, item);
                MarkDirty();
            }
            else if (Style.IsWatch)
            {
                Text = Keypad.Type(_text, item);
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
            return Keyboard is not null ? Keyboard.Erases(item) : HasKeys && Keypad.Erases(item);
        }

        internal override bool Slides(int item)
        {
            return Keyboard is not null;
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

        /// <summary>On a watch, the dialog the field is in opened: what it is typed or picked with starts again.</summary>
        internal void Start()
        {
            StartPicker();
            Keyboard?.Start();
        }

        /// <summary>On a watch, the picker starts again on what the field holds, or on its hint when it holds nothing.</summary>
        internal void StartPicker()
        {
            Picker?.Start(_text.Length > 0 ? _text : _hint);
        }

        /// <summary>On a watch, what the picker shows is what the field holds.</summary>
        internal void TakePicked()
        {
            if (Picker is not null)
            {
                _text = Picker.Text;
                MarkDirty();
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

        /// <summary>The end of a text, as many of its last characters as fit in the room.</summary>
        private static string EndOf(string text, int room, Font font)
        {
            int used = 0;
            int first = text.Length;
            while (first > 0 && used + font.GetAdvance(text[first - 1]) <= room)
            {
                first--;
                used += font.GetAdvance(text[first]);
            }

            return text.Substring(first);
        }

        /// <summary>Whether a key's character is one a text holds, as a text area takes it.</summary>
        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }
    }
}
