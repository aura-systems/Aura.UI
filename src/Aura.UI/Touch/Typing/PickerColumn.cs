// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Input;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A number of a <see cref="Picker"/>, on a drum: it turns under a finger, which can throw it,
    /// and with the wheel, a notch a number. It stops on a number, whatever turned it.
    /// </summary>
    internal sealed class PickerColumn
    {
        /// <summary>The height of a number on the drum.</summary>
        public const int RowHeight = 52;

        /// <summary>How long after the wheel turned the drum it goes to the nearest number, in milliseconds.</summary>
        private const long SettleDelay = 150;

        /// <summary>How fast it goes there, in pixels a second, and the longest step of it, in milliseconds.</summary>
        private const long SettleSpeed = 300;
        private const long MaxStep = 50;

        private readonly Scroller _scroller = new();
        private readonly Action _changed;
        private readonly int _first;

        /// <summary>Whether the first number comes after the last one.</summary>
        private readonly bool _wraps;

        private int _value;
        private int _last;
        private bool _held;

        /// <summary>Whether another number was picked since <see cref="TakeStep"/> was last called.</summary>
        private bool _stepped;

        /// <summary>The part of a pixel the wheel turned the drum by and it has not gone yet.</summary>
        private int _wheelRest;

        /// <summary>When the wheel last turned the drum, and when it was last looked at.</summary>
        private long _turned;
        private long _passed;

        /// <summary>The number picked.</summary>
        public int Value
        {
            get => _value;
            set => _value = Math.Clamp(value, _first, _last);
        }

        /// <summary>The last number of the drum: a number picked that is past it becomes it.</summary>
        public int Last
        {
            get => _last;
            set
            {
                _last = value;
                Value = _value;
            }
        }

        /// <summary>How far the drum is turned past the number picked, in pixels, positive towards the next one.</summary>
        public int Offset { get; private set; }

        /// <summary>Whether the drum still turns after a throw.</summary>
        public bool IsMoving => _scroller.IsMoving;

        /// <param name="changed">Called each time the drum turned.</param>
        public PickerColumn(int first, int last, bool wraps, Action changed)
        {
            _first = first;
            _last = last;
            _value = first;
            _wraps = wraps;
            _changed = changed;
        }

        /// <summary>The number that far from the one picked, null past an end.</summary>
        public int? At(int distance)
        {
            int count = _last - _first + 1;
            int place = _value - _first + distance;
            if (!_wraps && (place < 0 || place >= count))
            {
                return null;
            }

            return _first + (((place % count) + count) % count);
        }

        /// <summary>Whether the drum went to another number since the last call.</summary>
        public bool TakeStep()
        {
            bool stepped = _stepped;
            _stepped = false;
            return stepped;
        }

        /// <summary>Stops the drum on the number picked.</summary>
        public void Stop()
        {
            _scroller.Stop();
            _held = false;
            _stepped = false;
            _wheelRest = 0;
            Offset = 0;
        }

        /// <summary>The wheel turned: <see cref="PointerManager.WheelNotch"/> is a number.</summary>
        public void Turn(int wheel, long now)
        {
            _scroller.Stop();
            _turned = now;
            _wheelRest += wheel * RowHeight;
            int distance = _wheelRest / PointerManager.WheelNotch;
            _wheelRest -= distance * PointerManager.WheelNotch;
            Move(distance);
        }

        /// <summary>Goes to the number after the one picked, or before it, for a finger that tapped it.</summary>
        public void Step(int direction)
        {
            if (At(direction) is int next)
            {
                _value = next;
                _stepped = true;
                Offset -= direction * RowHeight;
                _turned = 0;
                _changed();
            }
        }

        /// <summary>A finger went down on the drum, which stops it.</summary>
        public void Press(int y, long now)
        {
            _held = true;
            _scroller.Press(y, now);
        }

        /// <summary>The finger moved far enough: the drum follows it from there.</summary>
        public void StartDrag(int y, long now)
        {
            _scroller.StartDrag(y, now);
        }

        public void Drag(int y, long now)
        {
            Move(_scroller.Drag(y, now));
        }

        /// <summary>The finger lifted.</summary>
        /// <param name="dragged">Whether it turned the drum, which then goes on if it was thrown.</param>
        public void Lift(bool dragged, long now)
        {
            _held = false;
            _turned = 0;
            if (dragged)
            {
                _scroller.Lift(now);
            }
        }

        /// <summary>Goes on after a throw, then to the nearest number. Call it once a pass.</summary>
        public void Pass(long now)
        {
            long elapsed = Math.Min(now - _passed, MaxStep);
            _passed = now;
            if (_held)
            {
                return;
            }

            if (_scroller.IsMoving)
            {
                Move(_scroller.Glide(now));
                return;
            }

            if (Offset != 0 && now - _turned >= SettleDelay)
            {
                int step = (int)Math.Clamp(SettleSpeed * elapsed / 1000, 1, Math.Abs(Offset));
                Offset -= Math.Sign(Offset) * step;
                _wheelRest = 0;
                _changed();
            }
        }

        /// <summary>Turns the drum by that many pixels, as far as it goes: past half the way to a number, it is the one picked.</summary>
        private void Move(int distance)
        {
            if (distance == 0)
            {
                return;
            }

            Offset += distance;
            while (Math.Abs(Offset) > RowHeight / 2 && At(Math.Sign(Offset)) is int next)
            {
                int direction = Math.Sign(Offset);
                _value = next;
                _stepped = true;
                Offset -= direction * RowHeight;
            }

            if (At(Math.Sign(Offset)) is null)
            {
                // At an end: there is nothing to turn to.
                Offset = 0;
                _scroller.Stop();
            }

            _changed();
        }
    }
}
