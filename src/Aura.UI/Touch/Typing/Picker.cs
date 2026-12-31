// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Drawing;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The numbers of a time, of a date or of a length of time, each on a drum, side by side on a
    /// watch. One of them is the wheel's, outlined in the accent: the wheel turns it, and pressed
    /// goes to the next. A finger turns any of them, and a tap on a number of a drum picks it.
    /// </summary>
    internal sealed class Picker
    {
        /// <summary>How many numbers of a drum are seen on each side of the one picked, and in all.</summary>
        private const int Side = 1;
        private const int Rows = Side + 1 + Side;

        public const int Height = Rows * PickerColumn.RowHeight;

        /// <summary>The width of a number of two digits, of one of four, and of the mark after a number.</summary>
        private const int ColumnWidth = 84;
        private const int YearWidth = 124;
        private const int MarkWidth = 26;
        private const int SlashWidth = 16;

        private const int Radius = 22;
        private const int Border = 2;

        /// <summary>How much of its color a number has once it is no more the one picked, of 256, and over how many pixels more it is gone.</summary>
        private const int Whole = 256;
        private const int NextLevel = 110;
        private const int FadeHeight = 14;

        /// <summary>What is written after each number: what separates it from the next, or its unit.</summary>
        private static readonly string[] s_timeMarks = [":", ""];
        private static readonly string[] s_dateMarks = ["/", "/", ""];
        private static readonly string[] s_durationMarks = ["h", "m", "s"];

        private readonly FieldKeys _keys;
        private readonly PickerColumn[] _columns;
        private readonly int[] _numbers;
        private readonly string[] _marks;
        private readonly Action _changed;

        /// <summary>The number the wheel turns.</summary>
        private int _selected;

        /// <summary>The number a finger is on, and whether it still turned when the finger landed: a tap then only stops it.</summary>
        private int _held;
        private bool _stopped;

        /// <summary>What the numbers make, as a text.</summary>
        public string Text => PickedText.Write(_keys, _numbers);

        /// <param name="keys">What is picked: something <see cref="Picks"/> says yes to.</param>
        /// <param name="changed">Called when a number turned.</param>
        public Picker(FieldKeys keys, Action changed)
        {
            _keys = keys;
            _changed = changed;
            _numbers = PickedText.Read(keys, string.Empty);
            _marks = keys == FieldKeys.Time ? s_timeMarks : keys == FieldKeys.Date ? s_dateMarks : s_durationMarks;
            _columns = new PickerColumn[_numbers.Length];
            for (int i = 0; i < _columns.Length; i++)
            {
                int first = PickedText.FirstOf(keys, i);
                _columns[i] = new PickerColumn(first, PickedText.LastOf(keys, i, _numbers), first < PickedText.FirstYear, NoteTurn);
            }
        }

        /// <summary>Whether a field that holds that has its numbers picked.</summary>
        public static bool Picks(FieldKeys keys)
        {
            return PickedText.CountOf(keys) > 0;
        }

        /// <summary>Stops on the numbers of a text, the first of them the wheel's.</summary>
        public void Start(string text)
        {
            _selected = 0;
            int[] numbers = PickedText.Read(_keys, text);
            for (int i = 0; i < _columns.Length; i++)
            {
                _numbers[i] = numbers[i];
                _columns[i].Stop();
                _columns[i].Last = PickedText.LastOf(_keys, i, numbers);
                _columns[i].Value = numbers[i];
            }
        }

        /// <summary>Gives the wheel the next number.</summary>
        /// <returns>False when it has the last one already.</returns>
        public bool SelectNext()
        {
            if (_selected == _columns.Length - 1)
            {
                return false;
            }

            _selected++;
            _changed();
            return true;
        }

        /// <summary>The wheel turned.</summary>
        public void Turn(int wheel, long now)
        {
            _columns[_selected].Turn(wheel, now);
        }

        /// <summary>The numbers that were thrown go on, and each goes to the nearest. Call it once a pass.</summary>
        public void Pass(long now)
        {
            for (int i = 0; i < _columns.Length; i++)
            {
                _columns[i].Pass(now);
            }
        }

        /// <summary>Whether one of the numbers went to another since the last call.</summary>
        public bool TakeStep()
        {
            bool stepped = false;
            for (int i = 0; i < _columns.Length; i++)
            {
                stepped |= _columns[i].TakeStep();
            }

            return stepped;
        }

        /// <summary>A finger went down on an item of the picker.</summary>
        public void Press(int item, int y, long now)
        {
            _held = item / Rows;
            _stopped = _columns[_held].IsMoving;
            _columns[_held].Press(y, now);
        }

        /// <summary>The finger moved up or down far enough: the number under it is the wheel's, and follows it.</summary>
        public void StartDrag(int y, long now)
        {
            _selected = _held;
            _columns[_held].StartDrag(y, now);
        }

        public void Drag(int y, long now)
        {
            _columns[_held].Drag(y, now);
        }

        /// <summary>The finger lifted.</summary>
        /// <param name="dragged">Whether it turned the number it was on.</param>
        public void Lift(bool dragged, long now)
        {
            _columns[_held].Lift(dragged, now);
        }

        /// <summary>The finger tapped an item: its number is the wheel's, and goes to the one tapped.</summary>
        public void Tap(int item)
        {
            _selected = item / Rows;
            int direction = (item % Rows) - Side;
            if (direction != 0 && !_stopped)
            {
                _columns[_selected].Step(direction);
            }

            _changed();
        }

        /// <summary>The item at that place of the panel: a third of a number's drum. <see cref="TouchComponent.NoItem"/> between two.</summary>
        public int ItemAt(Painter painter, int top, int x, int y)
        {
            int left = painter.CenterX - (Width() / 2);
            for (int i = 0; i < _columns.Length && y >= top && y < top + Height; i++)
            {
                if (x >= left && x < left + WidthOf(i))
                {
                    return (i * Rows) + ((y - top) / PickerColumn.RowHeight);
                }

                left += WidthOf(i) + WidthOfMark(i);
            }

            return TouchComponent.NoItem;
        }

        /// <summary>Paints the numbers, their top at that height of the panel.</summary>
        /// <param name="pressed">The item under the finger.</param>
        public void Paint(Painter painter, int top, int pressed)
        {
            ThemeColors colors = Theme.Colors;
            Font small = Theme.Style.Small;
            int left = painter.CenterX - (Width() / 2);
            for (int i = 0; i < _columns.Length; i++)
            {
                int width = WidthOf(i);
                Color fill = pressed != TouchComponent.NoItem && pressed / Rows == i ? colors.SurfacePressed : colors.Surface;
                if (i == _selected)
                {
                    painter.FillRounded(left, top, width, Height, Radius, Theme.Accent.PressedColor);
                    painter.FillRounded(left + Border, top + Border, width - (Border * 2), Height - (Border * 2), Radius - Border, fill);
                }
                else
                {
                    painter.FillRounded(left, top, width, Height, Radius, fill);
                }

                PaintNumbers(painter, _columns[i], left + (width / 2), top + (Height / 2), fill);
                left += width;

                int room = WidthOfMark(i);
                string mark = _marks[i];
                painter.DrawText(mark, small, colors.DimText, left + ((room - small.MeasureString(mark)) / 2), top + ((Height - small.Height) / 2));
                left += room;
            }
        }

        /// <summary>Paints the numbers of a drum around its middle: they lose their color as they go away from it, and are gone before its edge.</summary>
        private static void PaintNumbers(Painter painter, PickerColumn column, int centerX, int centerY, Color fill)
        {
            Font font = Theme.Style.Numbers;
            for (int i = -Side; i <= Side; i++)
            {
                PaintNumber(i);
            }

            // The one that comes in as the drum turns.
            PaintNumber(column.Offset < 0 ? -Side - 1 : Side + 1);

            void PaintNumber(int place)
            {
                int down = (place * PickerColumn.RowHeight) - column.Offset;
                int distance = Math.Abs(down);
                if (distance >= PickerColumn.RowHeight + FadeHeight || column.At(place) is not int number)
                {
                    return;
                }

                int level = distance <= PickerColumn.RowHeight
                    ? Whole - ((Whole - NextLevel) * distance / PickerColumn.RowHeight)
                    : NextLevel * (PickerColumn.RowHeight + FadeHeight - distance) / FadeHeight;
                string text = PickedText.Number(number);
                painter.DrawText(text, font, Mix(fill, Theme.Colors.Text, level), centerX - (font.MeasureString(text) / 2), centerY + down - (font.Height / 2));
            }
        }

        /// <summary>A color between two: the first at 0, the second at <see cref="Whole"/>.</summary>
        private static Color Mix(Color from, Color to, int level)
        {
            return Color.FromArgb(
                from.R + ((to.R - from.R) * level / Whole),
                from.G + ((to.G - from.G) * level / Whole),
                from.B + ((to.B - from.B) * level / Whole));
        }

        private int Width()
        {
            int width = 0;
            for (int i = 0; i < _columns.Length; i++)
            {
                width += WidthOf(i) + WidthOfMark(i);
            }

            return width;
        }

        private int WidthOf(int column)
        {
            return PickedText.FirstOf(_keys, column) >= PickedText.FirstYear ? YearWidth : ColumnWidth;
        }

        private int WidthOfMark(int column)
        {
            return _marks[column].Length == 0 ? 0 : _keys == FieldKeys.Date ? SlashWidth : MarkWidth;
        }

        /// <summary>A number turned: a day follows its month and its year.</summary>
        private void NoteTurn()
        {
            for (int i = _columns.Length - 1; i >= 0; i--)
            {
                _columns[i].Last = PickedText.LastOf(_keys, i, _numbers);
                _numbers[i] = _columns[i].Value;
            }

            _changed();
        }
    }
}
