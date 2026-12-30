// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Diagnostics;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The finger that scrolls, for all that scrolls under one: a list, a text, a whole column. It
    /// says how many pixels to go, and goes on after a finger that was moving when it lifted,
    /// slower and slower. How far a finger moves before it scrolls is its owner's to look at, who
    /// knows what else a press can become.
    /// </summary>
    internal sealed class Scroller
    {
        private int _lastY;

        /// <summary>The speed of the finger, then of what it threw, in pixels a second: positive towards the end.</summary>
        private float _speed;
        private int _speedY;
        private long _speedTime;
        private long _glideTime;

        /// <summary>The part of a pixel a throw has gone and not scrolled yet.</summary>
        private float _rest;

        /// <summary>Whether what was thrown still moves.</summary>
        public bool IsMoving => _speed != 0f;

        /// <summary>The time, in the milliseconds the touch components count.</summary>
        public static long Now => Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;

        /// <summary>The finger went down, which stops what was moving.</summary>
        public void Press(int y, long now)
        {
            _speed = 0f;
            _speedY = y;
            _speedTime = now;
        }

        /// <summary>The finger moved far enough: it scrolls from there.</summary>
        public void StartDrag(int y, long now)
        {
            _lastY = y;
            _speedY = y;
            _speedTime = now;
        }

        /// <summary>The finger that scrolls is there now.</summary>
        /// <returns>How many pixels to scroll, positive towards the end.</returns>
        public int Drag(int y, long now)
        {
            int moved = _lastY - y;
            _lastY = y;

            long elapsed = now - _speedTime;
            TouchStyle style = TouchSkin.Style;
            if (elapsed >= style.SpeedMilliseconds)
            {
                _speed = Math.Clamp((_speedY - y) * 1000f / elapsed, -style.MaxSpeed, style.MaxSpeed);
                _speedY = y;
                _speedTime = now;
            }

            return moved;
        }

        /// <summary>The finger that scrolled lifted. One that rested before it did throws nothing.</summary>
        public void Lift(long now)
        {
            if (now - _speedTime > TouchSkin.Style.RestMilliseconds)
            {
                _speed = 0f;
            }

            _glideTime = now;
            _rest = 0f;
        }

        /// <summary>Goes on after a throw. Call it once a pass while no finger is down.</summary>
        /// <returns>How many pixels to scroll. The owner that is at its end calls <see cref="Stop"/>.</returns>
        public int Glide(long now)
        {
            TouchStyle style = TouchSkin.Style;
            long elapsed = Math.Min(now - _glideTime, style.MaxStepMilliseconds);
            if (_speed == 0f || elapsed <= 0)
            {
                return 0;
            }

            _glideTime = now;
            _rest += _speed * elapsed / 1000f;
            int whole = (int)_rest;
            _rest -= whole;

            _speed -= _speed * Math.Min(1f, style.Friction * elapsed / 1000f);
            if (MathF.Abs(_speed) < style.StopSpeed)
            {
                _speed = 0f;
                return 0;
            }

            return whole;
        }

        public void Stop()
        {
            _speed = 0f;
        }
    }
}
