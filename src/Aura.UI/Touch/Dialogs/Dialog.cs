// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System;
using System.Collections.Generic;

namespace Aura.UI.Touch
{
    /// <summary>
    /// A question a screen asks over everything else it shows: a title, a text, a field to type in
    /// when it asks for one, and one or two buttons. The second button goes on with what the dialog
    /// asks; the first, which every dialog has, leaves it. Either closes the dialog. A question with
    /// more than one way to go on has a button for each in place of the second, one under the other.
    /// <para>
    /// On a phone it is a card over the screen. On a watch it has
    /// the whole panel, and is a column as the screen's is: a long text scrolls. One whose field has
    /// its numbers picked has no text under its title there, which leaves the panel to them, and one
    /// whose field has a keyboard has no title either: the field's hint says what is typed.
    /// </para>
    /// </summary>
    public sealed class Dialog : TouchComponent
    {
        private const int Padding = 32;

        /// <summary>On a phone, the space between the dialog's parts, and between its title and the text under it.</summary>
        private const int Gap = 24;
        private const int TextGap = 16;

        /// <summary>How many items a part can have: the dialog's own count them part after part.</summary>
        private const int ItemsPerPart = 100;

        private readonly Label _message = new(string.Empty, LabelKind.Message, true);
        private readonly bool _goesOn;

        /// <summary>What the dialog is made of, top to bottom.</summary>
        private List<TouchComponent> Parts { get; } = [];

        /// <summary>On a watch, how far the dialog is scrolled.</summary>
        internal int Scroll { get; set; }

        /// <summary>The field the dialog has a text typed in, null for a dialog that asks for none.</summary>
        public TextField? Field { get; }

        /// <summary>Called when the dialog is left by either button, before what the button is for.</summary>
        public Action? Closing { get; set; }

        /// <summary>Called once the dialog is closed by the button that goes on, by Enter in its field, or by the wheel of a watch.</summary>
        public Action? Accepted { get; set; }

        /// <summary>What the dialog says under its title. A phone's card takes the height of its text.</summary>
        public string Message
        {
            get => _message.Text;
            set => _message.Text = value;
        }

        protected override int PaintedWidth => Width - (Padding * 2);

        /// <param name="width">The width of a phone's card.</param>
        /// <param name="accept">What the button that goes on says, null for a dialog that only tells.</param>
        /// <param name="cancel">What the button that leaves the dialog says.</param>
        /// <param name="hasField">Whether the dialog has a field to type in.</param>
        /// <param name="choices">The ways to go on, top to bottom, each with its Click, which the dialog holds from now on. A tap on one closes the dialog, then calls it.</param>
        public Dialog(int width, string title, string? accept, string cancel, bool hasField, IReadOnlyList<Button>? choices = null) : base(0, 0, width, 0)
        {
            _goesOn = accept is not null;
            Parts.Add(new Heading { Title = title });
            Parts.Add(_message);
            if (hasField)
            {
                Field = new TextField(0, 0, PaintedWidth)
                {
                    Enter = Accept
                };
                Parts.Add(Field);
            }

            foreach (Button choice in choices ?? [])
            {
                // A watch taps the dialog's parts itself, so the button is what closes the dialog.
                Action? click = choice.Click;
                choice.Click = () =>
                {
                    Closing?.Invoke();
                    click?.Invoke();
                };
                Parts.Add(choice);
            }

            Parts.Add(new DialogButtons(cancel, accept, Cancel, Accept));
            for (int i = 0; i < Parts.Count; i++)
            {
                Parts[i].HoldIn(PartChanged);
            }

            PartChanged();
        }

        /// <summary>Leaves the dialog as its first button does: nothing comes of it.</summary>
        public void Cancel()
        {
            Closing?.Invoke();
        }

        /// <summary>
        /// On a watch, the wheel was pressed: it goes to the next number of the field, and past the
        /// last one goes on with what the dialog asks, as at once when the field is typed on keys. A
        /// dialog with no field is a question, which only its buttons answer.
        /// </summary>
        internal void GoToNext()
        {
            if (Field is not null && Field.Picker?.SelectNext() != true)
            {
                Accept();
            }
        }

        /// <summary>On a watch, adds what the dialog shows, top to bottom.</summary>
        internal void Collect(List<TouchComponent> into)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                TouchComponent part = Parts[i];
                bool left = Field?.Keyboard is not null ? part is Heading || ReferenceEquals(part, _message)
                    : Field?.Picker is not null && ReferenceEquals(part, _message);
                if (!left)
                {
                    into.Add(part);
                }
            }
        }

        /// <summary>The keys first, for the field.</summary>
        public override void Update()
        {
            Field?.TakeKeys();
            base.Update();
        }

        public override void Paint(Painter painter, int top)
        {
            painter.DrawFrame(Theme.GetFrame("window.dialog"), 0, top, Width, Height);
            for (int i = 0; i < Parts.Count; i++)
            {
                TouchComponent part = Parts[i];
                part.PressedItem = PressedItem != NoItem && PressedItem / ItemsPerPart == i ? PressedItem % ItemsPerPart : NoItem;
                part.Paint(painter, top + part.Top);
            }
        }

        public override int ItemAt(Painter painter, int top, int x, int y)
        {
            for (int i = 0; i < Parts.Count; i++)
            {
                TouchComponent part = Parts[i];
                int partTop = top + part.Top;
                if (y >= partTop && y < partTop + part.MeasuredHeight)
                {
                    int item = part.ItemAt(painter, partTop, x, y);
                    return item == NoItem ? NoItem : (i * ItemsPerPart) + item;
                }
            }

            return NoItem;
        }

        public override void Tap(int item)
        {
            Parts[item / ItemsPerPart].Tap(item % ItemsPerPart);
        }

        /// <summary>Goes on with what the dialog asks. A dialog that only tells has nothing to go on with.</summary>
        private void Accept()
        {
            if (_goesOn)
            {
                Field?.TakePicked();
                Closing?.Invoke();
                Accepted?.Invoke();
            }
        }

        /// <summary>A part changed. On a phone the parts are placed again on the card, which takes the height of them all.</summary>
        private void PartChanged()
        {
            if (!Style.IsWatch)
            {
                int bottom = Padding;
                for (int i = 0; i < Parts.Count; i++)
                {
                    TouchComponent part = Parts[i];
                    part.Measure(PaintedWidth);
                    if (part.MeasuredHeight > 0 && i > 0)
                    {
                        bottom += ReferenceEquals(part, _message) ? TextGap : Gap;
                    }

                    part.Top = bottom;
                    bottom += part.MeasuredHeight;
                }

                if (bottom + Padding != Height)
                {
                    SetSize(Width, bottom + Padding);
                }
            }

            MarkDirty();
        }
    }
}
