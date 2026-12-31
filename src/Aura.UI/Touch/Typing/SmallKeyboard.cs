// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Aura.UI.Skins;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The keyboard a password is typed on, on a watch: letters, a page of digits with the signs that
    /// are typed most, and a page of the others, which together are all a password can be made of.
    /// Four rows, each as wide as the round panel leaves room for where it is.
    /// <para>
    /// A key is narrower than a finger. So the character under the finger is shown larger above it,
    /// the finger can slide to the key it wanted, and the key is typed when it lifts
    /// (<see cref="TouchComponent.Slides"/>). There is no space between two keys that would type nothing.
    /// </para>
    /// </summary>
    internal sealed class SmallKeyboard
    {
        /// <summary>The height of the keys together.</summary>
        public const int Height = (Rows * KeyHeight) + ((Rows - 1) * Gap);

        private const int Rows = 4;
        private const int KeyHeight = 46;
        private const int Gap = 4;
        private const int Radius = 12;

        /// <summary>The widest a key of a character is, and the key beside the space bar.</summary>
        private const int MaxKeyWidth = 48;
        private const int PageKeyWidth = 88;

        /// <summary>What shows the character under the finger: its size, and how far it is above the key.</summary>
        private const int BubbleWidth = 60;
        private const int BubbleHeight = 58;
        private const int BubbleGap = 4;
        private const int BubbleRadius = 18;

        /// <summary>The line that marks the space bar.</summary>
        private const int SpaceMarkWidth = 72;
        private const int SpaceMarkHeight = 3;

        /// <summary>The numbers of a row's keys start at the row's own multiple of this.</summary>
        private const int KeysPerRow = 10;

        // The keys that type nothing, by characters no text holds.
        private const char Shift = '\u0001';
        private const char Erase = '\u0002';
        private const char Letters = '\u0003';
        private const char Digits = '\u0004';
        private const char Signs = '\u0005';

        private static readonly string[] s_letters = ["qwertyuiop", "asdfghjkl", "\u0001zxcvbnm\u0002", "\u0004 "];
        private static readonly string[] s_digits = ["1234567890", "-_.,@#&%+=", "\u0005!?$*:;/\u0002", "\u0003 "];
        private static readonly string[] s_signs = ["()[]{}", "<>|\\^~", "\u0004\"'`\u0002", "\u0003 "];

        private string[] _page = s_letters;
        private ShiftState _shift;

        /// <summary>Shows the letters again, small.</summary>
        public void Start()
        {
            _page = s_letters;
            _shift = ShiftState.Off;
        }

        /// <summary>Whether a key is the one that takes a character away.</summary>
        public bool Erases(int key)
        {
            return key != TouchComponent.NoItem && KeyOf(key) == Erase;
        }

        /// <summary>The text once a key was typed after it. One that types nothing changes the keyboard.</summary>
        public string Type(string text, int key)
        {
            char typed = KeyOf(key);
            switch (typed)
            {
                case Shift:
                    // Twice for more than one capital, and once more to go back.
                    _shift = _shift == ShiftState.Off ? ShiftState.Once : _shift == ShiftState.Once ? ShiftState.Locked : ShiftState.Off;
                    return text;
                case Erase:
                    return text.Length == 0 ? text : text.Substring(0, text.Length - 1);
                case Letters:
                case Digits:
                case Signs:
                    _page = typed == Letters ? s_letters : typed == Digits ? s_digits : s_signs;
                    _shift = ShiftState.Off;
                    return text;
                default:
                    string longer = $"{text}{Shown(typed)}";
                    if (_shift == ShiftState.Once)
                    {
                        _shift = ShiftState.Off;
                    }

                    return longer;
            }
        }

        /// <summary>Paints the keys, their top at that height of the panel, and over them what the finger is on.</summary>
        public void Paint(Painter painter, int top, int pressed)
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int i = 0; i < _page[row].Length; i++)
                {
                    int key = (row * KeysPerRow) + i;
                    Place(painter, top, key, out int x, out int y, out int width);
                    PaintKey(painter, _page[row][i], x + 1, y, width - 2, key == pressed);
                }
            }

            if (pressed != TouchComponent.NoItem && KeyOf(pressed) > ' ')
            {
                PaintBubble(painter, top, pressed);
            }
        }

        /// <summary>The key at that place of the panel, <see cref="TouchComponent.NoItem"/> outside of the rows.</summary>
        public int KeyAt(Painter painter, int top, int x, int y)
        {
            if (y < top || y >= top + Height)
            {
                return TouchComponent.NoItem;
            }

            int row = (y - top) / (KeyHeight + Gap);
            for (int i = 0; i < _page[row].Length; i++)
            {
                int key = (row * KeysPerRow) + i;
                Place(painter, top, key, out int left, out _, out int width);
                if (x >= left && x < left + width)
                {
                    return key;
                }
            }

            return TouchComponent.NoItem;
        }

        private char KeyOf(int key)
        {
            return _page[key / KeysPerRow][key % KeysPerRow];
        }

        /// <summary>A key's character as it is typed now.</summary>
        private char Shown(char key)
        {
            return _shift == ShiftState.Off ? key : char.ToUpperInvariant(key);
        }

        /// <summary>Where a key is: the row in the middle of the panel, each of its keys as wide as the others but the space bar.</summary>
        private void Place(Painter painter, int top, int key, out int x, out int y, out int width)
        {
            int row = key / KeysPerRow;
            int place = key % KeysPerRow;
            y = top + (row * (KeyHeight + Gap));
            int room = painter.WidthAt(y, KeyHeight);
            if (row == Rows - 1)
            {
                x = painter.CenterX - (room / 2) + (place * PageKeyWidth);
                width = place == 0 ? PageKeyWidth : room - PageKeyWidth;
                return;
            }

            int count = _page[row].Length;
            width = Math.Min(MaxKeyWidth, room / count);
            x = painter.CenterX - (width * count / 2) + (place * width);
        }

        private void PaintKey(Painter painter, char key, int x, int y, int width, bool pressed)
        {
            ThemeColors colors = Theme.Colors;
            bool locked = key == Shift && _shift == ShiftState.Locked;
            painter.FillRounded(x, y, width, KeyHeight, Radius, pressed ? colors.SurfacePressed : locked ? Theme.Accent.Color : colors.Surface);
            if (key is Shift or Erase)
            {
                Frame picture = Theme.GetFrame(key == Erase ? "button.key.backspace" : _shift == ShiftState.Off ? "button.key.shift" : "button.key.shift.on");
                painter.DrawPicture(picture, x, y, width, KeyHeight);
                return;
            }

            if (key == ' ')
            {
                painter.Canvas.DrawFilledRectangle(colors.DimText, x + ((width - SpaceMarkWidth) / 2), y + ((KeyHeight - SpaceMarkHeight) / 2), SpaceMarkWidth, SpaceMarkHeight);
                return;
            }

            string text = key switch
            {
                Letters => "abc",
                Digits => "123",
                Signs => "#+",
                _ => Shown(key).ToString()
            };
            Font font = Theme.Style.Small;
            painter.DrawText(text, font, key < ' ' ? colors.DimText : colors.Text, x + ((width - font.MeasureString(text)) / 2), y + ((KeyHeight - font.Height) / 2));
        }

        /// <summary>The character under the finger, above it, where the finger does not hide it.</summary>
        private void PaintBubble(Painter painter, int top, int key)
        {
            Place(painter, top, key, out int x, out int y, out int width);
            int bubbleTop = y - BubbleGap - BubbleHeight;

            // Above the first row the panel is narrower than the keys: the bubble stays inside.
            int half = painter.WidthAt(bubbleTop, BubbleHeight) / 2;
            int left = Math.Clamp(x + ((width - BubbleWidth) / 2), painter.CenterX - half, painter.CenterX + half - BubbleWidth);
            painter.FillRounded(left, bubbleTop, BubbleWidth, BubbleHeight, BubbleRadius, Theme.Accent.Color);

            Font font = Theme.Style.Numbers;
            string text = Shown(KeyOf(key)).ToString();
            painter.DrawText(text, font, Theme.Colors.Text, left + ((BubbleWidth - font.MeasureString(text)) / 2), bubbleTop + ((BubbleHeight - font.Height) / 2));
        }

        /// <summary>What the letters are.</summary>
        private enum ShiftState
        {
            Off,

            /// <summary>The next one is a capital.</summary>
            Once,

            /// <summary>They are capitals until Shift is typed again.</summary>
            Locked
        }
    }
}
