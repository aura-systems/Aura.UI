// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using Aura.UI.Drawing;
using Cosmos.Kernel.System.Graphics.Fonts;

namespace Aura.UI.Touch
{
    /// <summary>
    /// How the touch components are arranged and how they answer the finger: the same components,
    /// for a phone's screen and for a watch's round panel. The host gives one to
    /// <see cref="Theme.Use"/>, made by <see cref="ForPhone"/> or <see cref="ForWatch"/>.
    /// <list type="bullet">
    /// <item>On a phone each component has its place on the screen, drawn with the frames of the
    /// skin: a card is a panel of rows with the values on their right, a list scrolls its rows in
    /// its frame, a bar of commands and a keyboard stay at the bottom.</item>
    /// <item>On a watch (<see cref="IsWatch"/>) the components are one under the other and scroll
    /// as a whole: each row is a shape of its own, as wide as the round
    /// panel leaves room for where it is, with its value under its title.</item>
    /// </list>
    /// </summary>
    public sealed class Style
    {
        /// <summary>No limit, for a time in milliseconds.</summary>
        private const long Unlimited = long.MaxValue;

        /// <summary>Whether it is a watch's: the components are in a column that scrolls as a whole, on a round panel.</summary>
        public bool IsWatch { get; private init; }

        /// <summary>The font of a component's text.</summary>
        public Font Body { get; }

        /// <summary>The font of the text that says less, on a panel too small for one size: the body's own on a phone.</summary>
        public Font Small { get; private init; }

        /// <summary>The font of a time that is looked at (a timer, a stopwatch).</summary>
        public Font Large { get; }

        /// <summary>The font of the numbers a watch has picked: the body's own on a phone, where they are typed.</summary>
        public Font Numbers { get; private init; }

        /// <summary>What ends a text that was cut.</summary>
        public string Ellipsis { get; private init; } = "...";

        /// <summary>What a text area with no text says on a watch, where it is read and not written.</summary>
        public string NoTextNote { get; private init; } = string.Empty;

        /// <summary>How far a finger moves before its press is a scroll: under it, it still taps.</summary>
        internal int DragDistance { get; private init; }

        /// <summary>How long a finger stays before it is a hold.</summary>
        internal long HoldMilliseconds { get; private init; } = 500;

        /// <summary>The fastest a throw scrolls, in pixels a second.</summary>
        internal int MaxSpeed { get; private init; }

        /// <summary>The speed under which what was thrown stops, in pixels a second.</summary>
        internal float StopSpeed { get; private init; }

        /// <summary>The share of its speed what was thrown loses in a second.</summary>
        internal float Friction { get; private init; }

        /// <summary>
        /// How long the finger's speed is read over. A pointer reports where it is less often than
        /// the host asks: between two reports the finger looks still, and over less than this a
        /// speed is all or nothing.
        /// </summary>
        internal long SpeedMilliseconds { get; private init; }

        /// <summary>How long a finger may rest before it lifts and still throw.</summary>
        internal long RestMilliseconds { get; private init; } = Unlimited;

        /// <summary>The longest step of a throw in one pass, however long the pass took.</summary>
        internal long MaxStepMilliseconds { get; private init; } = Unlimited;

        private Style(Font body, Font large)
        {
            Body = body;
            Small = body;
            Numbers = body;
            Large = large;
        }

        /// <summary>The style of a phone's screen, 720 pixels wide with text in lines of 32.</summary>
        /// <param name="font">The font of every text.</param>
        public static Style ForPhone(Font font)
        {
            return new Style(font, LargeOf(font))
            {
                DragDistance = 14,
                MaxSpeed = 5000,
                StopSpeed = 40f,
                Friction = 2f,
                SpeedMilliseconds = 50,
                MaxStepMilliseconds = 100
            };
        }

        /// <summary>
        /// The style of a watch's round panel, some 400 pixels wide: a column, with the body in the
        /// size a phone writes in, a smaller one for what says less, and a larger one for the numbers
        /// that are picked.
        /// </summary>
        /// <param name="font">The font the sizes are made of. A bitmap font has one size, which all of them take.</param>
        /// <param name="noTextNote">What a text area with no text says, where a phone has a keyboard to write one with.</param>
        public static Style ForWatch(Font font, string noTextNote)
        {
            OutlineFont? outline = font as OutlineFont;
            return new Style(outline is null ? font : new OutlineFont(outline.TrueType, 38, 32, 26), LargeOf(font))
            {
                IsWatch = true,
                NoTextNote = noTextNote,
                Small = outline is null ? font : new OutlineFont(outline.TrueType, 30, 26, 21),
                Numbers = outline is null ? font : new OutlineFont(outline.TrueType, 56, 48, 39),
                Ellipsis = outline is not null && outline.TrueType.HasGlyph('\u2026') ? "\u2026" : "...",
                DragDistance = 12,
                MaxSpeed = 3500,
                StopSpeed = 30f,
                Friction = 3.5f,
                SpeedMilliseconds = 30,
                RestMilliseconds = 120
            };
        }

        private static Font LargeOf(Font font)
        {
            return font is OutlineFont outline ? new OutlineFont(outline.TrueType, 112, 84, 70) : font;
        }
    }
}
