// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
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
    /// <para>
    /// A column has no keyboard: a field shows what code gave it, and one that holds an address, a
    /// time, a date or a length of time has keys of its own under it (<see cref="Keys"/>).
    /// </para>
    /// </summary>
    public sealed class TextField : TouchComponent
    {
        private const int ScreenHeight = 72;

        private const int ColumnHeight = 60;
        private const int MaxColumnWidth = 300;
        private const int Radius = 18;
        private const int Border = 2;
        private const int ColumnPadding = 18;
        private const int KeysGap = 8;

        /// <summary>The most characters a field holds.</summary>
        public const int MaxLength = 255;

        private const int Padding = 20;
        private const int CaretWidth = 3;
        private const int CaretGap = 3;

        /// <summary>How far the selection reaches beyond the text, above, below and on each side.</summary>
        private const int SelectionMargin = 4;

        /// <summary>In a column, the text in the two sizes it can have: an address too wide for the field is written smaller, where another text is cut.</summary>
        private readonly FittedText _bodyText = new(string.Empty, Style.Body);
        private readonly FittedText _smallText = new(string.Empty, Style.Small);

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
        /// What the field holds when it is an address, a time, a date or a length of time: a column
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
        internal bool HasKeys => Style.IsColumn && _keys != FieldKeys.None;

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

        public TextField(int x, int y, int width) : base(x, y, width, Style.IsColumn ? ColumnHeight : ScreenHeight)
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
            MeasuredHeight = HasKeys ? ColumnHeight + KeysGap + Keypad.Height : Height;
        }

        public override void Paint(Painter painter, int top)
        {
            if (Style.IsColumn)
            {
                PaintInColumn(painter, top);
                return;
            }

            int width = painter.WidthAt(top, Height);
            int x = painter.CenterX - (width / 2);
            painter.DrawFrame(TouchSkin.GetFrame(_editing ? "input.normal" : "input.idle"), x, top, width, Height);

            Font font = Style.Body;
            int textY = top + ((Height - font.Height) / 2);
            int textX = x + Padding;
            int room = width - (Padding * 2) - CaretGap - CaretWidth;
            Frame caret = TouchSkin.GetFrame("cursor.caret");
            if (_text.Length == 0)
            {
                // The mark where the next character goes, then the hint, as much of it as the
                // field has room for.
                int hintX = textX;
                if (_editing)
                {
                    painter.DrawFrame(caret, textX + CaretGap, textY, CaretWidth, font.Height);
                    hintX += (CaretGap * 2) + CaretWidth;
                }

                painter.DrawText(_hint.Substring(0, Fit(_hint, room, font)), font, TouchSkin.DimTextColor, hintX, textY);
                return;
            }

            // While the field edits, the end of the text, as many characters as the field has
            // room for before the mark; at rest, its start.
            string shown;
            if (_editing)
            {
                int used = 0;
                int first = _text.Length;
                while (first > 0 && used + font.GetAdvance(_text[first - 1]) <= room)
                {
                    first--;
                    used += font.GetAdvance(_text[first]);
                }

                shown = _text.Substring(first);
            }
            else
            {
                shown = _text.Substring(0, Fit(_text, room, font));
            }

            int shownWidth = font.MeasureString(shown);
            if (_selected)
            {
                painter.DrawFrame(TouchSkin.GetFrame("input.selection"), textX - SelectionMargin, textY - SelectionMargin, shownWidth + (SelectionMargin * 2), font.Height + (SelectionMargin * 2));
            }

            painter.DrawText(shown, font, TouchSkin.TextColor, textX, textY);
            if (_editing && !_selected)
            {
                painter.DrawFrame(caret, textX + shownWidth + CaretGap, textY, CaretWidth, font.Height);
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            if (Style.IsColumn)
            {
                return HasKeys ? Keypad.KeyAt(painter, top + ColumnHeight + KeysGap, x, y) : NoItem;
            }

            int left = painter.CenterX - (painter.MaxWidth / 2);
            return y >= top && y < top + Height && x >= left && x < left + painter.MaxWidth ? 0 : NoItem;
        }

        /// <summary>In a column, the finger lifted on a key. On a phone, on the field: the editing starts with the whole text selected, or goes on with the caret at its end.</summary>
        public override void Tap(int item)
        {
            if (Style.IsColumn)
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

        private void PaintInColumn(Painter painter, int top)
        {
            TouchPalette palette = TouchSkin.Palette;
            Accent accent = TouchSkin.Accent;
            int width = Math.Min(painter.WidthAt(top, ColumnHeight), MaxColumnWidth);
            int x = painter.CenterX - (width / 2);

            // An outline in the accent: the field is the one the keys go to.
            painter.FillRounded(x, top, width, ColumnHeight, Radius, accent.Color);
            painter.FillRounded(x + Border, top + Border, width - (Border * 2), ColumnHeight - (Border * 2), Radius - Border, palette.Surface);

            int room = width - (ColumnPadding * 2) - CaretGap - CaretWidth;
            bool small = HasKeys && _bodyText.FullWidth > room;
            FittedText text = small ? _smallText : _bodyText;
            Font font = small ? Style.Small : Style.Body;
            int textTop = top + ((ColumnHeight - font.Height) / 2);
            int textLeft = x + ColumnPadding;
            if (_text.Length != 0)
            {
                painter.DrawText(text.For(room), font, palette.Text, textLeft, textTop);
            }
            else
            {
                painter.DrawText(_hint, font, palette.OffText, textLeft + CaretGap + CaretWidth + CaretGap, textTop);
            }

            painter.Canvas.DrawFilledRectangle(accent.PressedColor, textLeft + text.WidthFor(room) + CaretGap, textTop + 2, CaretWidth, font.Height - 4);
            if (HasKeys)
            {
                Keypad.Paint(painter, top + ColumnHeight + KeysGap, PressedItem, KeyedText.SeparatorOf(_keys));
            }
        }

        /// <summary>Whether a key's character is one a text holds, as the UI kit's text box takes it.</summary>
        private static bool IsTyped(char c)
        {
            return char.IsLetterOrDigit(c) || char.IsPunctuation(c) || char.IsSymbol(c) || c == ' ';
        }
    }
}
