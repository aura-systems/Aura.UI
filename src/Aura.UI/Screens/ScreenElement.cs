// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using Aura.UI.Touch;

namespace Aura.UI.Screens
{
    /// <summary>
    /// An element of a screen as an app's code sees it: found by its id (<see cref="IScreen.Find"/>),
    /// changed through its properties. Each kind of element has the ones that make sense for it:
    /// reading or setting another throws a <see cref="ScreenException"/>. Code that changes an
    /// element raises no event of the layout.
    /// </summary>
    public abstract class ScreenElement
    {
        /// <summary>The progress of a button that shows none.</summary>
        public const int NoProgress = Button.NoProgress;

        /// <summary>The id the layout file gives the element.</summary>
        public string Id { get; }

        /// <summary>The element's name in a layout file ("Label"), for a message.</summary>
        public string Kind { get; }

        /// <summary>
        /// What a label, a button or a command says, the right side of a row, what a field or a text
        /// area holds, what a dialog says under its title, the title of a page, or what a list says
        /// while it has no row.
        /// </summary>
        public virtual string Text
        {
            get => throw Missing("text");
            set => throw Missing("text");
        }

        /// <summary>
        /// Whether a component is shown, a page is the one shown, or a dialog is open. Showing a page
        /// takes the place of the one shown, and opening a dialog closes the one that is open.
        /// </summary>
        public virtual bool Visible
        {
            get => throw Missing("way to be shown or hidden");
            set => throw Missing("way to be shown or hidden");
        }

        /// <summary>Whether a command can be tapped. One that cannot is dimmed.</summary>
        public virtual bool IsEnabled
        {
            get => throw Missing("enabled state");
            set => throw Missing("enabled state");
        }

        /// <summary>Whether a switch is on.</summary>
        public virtual bool IsChecked
        {
            get => throw Missing("checked state");
            set => throw Missing("checked state");
        }

        /// <summary>
        /// How far what a button started is, in hundredths: the button fills from its left, and takes
        /// no tap meanwhile. <see cref="NoProgress"/> gives the button back.
        /// </summary>
        public virtual int Progress
        {
            get => throw Missing("progress");
            set => throw Missing("progress");
        }

        /// <summary>
        /// The row selected in a list, the one last tapped in a card, or the color chosen in a grid of
        /// colors, from 0, or -1 for none. Setting it scrolls nothing; an index past the last selects none.
        /// </summary>
        public virtual int SelectedIndex
        {
            get => throw Missing("selectedIndex");
            set => throw Missing("selectedIndex");
        }

        /// <summary>
        /// Whether a list is marking: each row then has a box a tap marks. A list that starts or
        /// stops marking has no mark.
        /// </summary>
        public virtual bool IsMarking
        {
            get => throw Missing("marks");
            set => throw Missing("marks");
        }

        /// <summary>What a field shows, dimmed, while it holds nothing.</summary>
        public virtual string Hint
        {
            get => throw Missing("hint");
            set => throw Missing("hint");
        }

        /// <summary>
        /// What a field holds when it is an address, a time, a date or a length of time: a watch then
        /// has keys for it, or has its numbers picked, where a phone has its keyboard.
        /// </summary>
        public virtual FieldKeys Keys
        {
            get => throw Missing("keys");
            set => throw Missing("keys");
        }

        /// <summary>Whether the element holds the text of a file, which is longer than what a screen has a use for otherwise.</summary>
        public virtual bool HoldsFileText => false;

        /// <summary>
        /// The text of a text area as a file holds it, which a system's storage reads and writes
        /// without the text passing through the app: the area keeps the ends of the file's lines for
        /// when the text is written again (<see cref="TextArea.FileText"/>).
        /// </summary>
        public virtual string FileText
        {
            get => throw Missing("text of a file");
            set => throw Missing("text of a file");
        }

        protected ScreenElement(string id, string kind)
        {
            Id = id;
            Kind = kind;
        }

        /// <summary>
        /// Replaces the rows of a list, which clears its selection. In a row, a tab separates the
        /// title, on the left, from the detail, on the right.
        /// </summary>
        public virtual void SetItems(IReadOnlyList<string> items)
        {
            throw Missing("items");
        }

        /// <summary>
        /// Replaces the rows of a list by rows that may have a picture and a note, which clears
        /// its selection and its marks.
        /// </summary>
        public virtual void SetRows(IReadOnlyList<ListRow> rows)
        {
            throw Missing("rows");
        }

        /// <summary>
        /// Adds rows after the ones a list has. Its selection, its marks and the place it is
        /// scrolled to stay.
        /// </summary>
        public virtual void AddRows(IReadOnlyList<ListRow> rows)
        {
            throw Missing("rows");
        }

        /// <summary>Gives a card other rows. Their taps are the rows' own to answer.</summary>
        public virtual void SetCardRows(IReadOnlyList<CardRow> rows)
        {
            throw Missing("card rows");
        }

        /// <summary>
        /// Replaces the colors of a grid of colors, each 0xRRGGBB, which chooses none. A grid has
        /// room for so many.
        /// </summary>
        public virtual void SetColors(IReadOnlyList<int> colors)
        {
            throw Missing("colors");
        }

        /// <summary>Scrolls a list no further than it takes to show a row whole.</summary>
        public virtual void ShowRow(int index)
        {
            throw Missing("rows");
        }

        /// <summary>Marks a row of a list that is marking, or clears its mark. An index of -1 is every row.</summary>
        public virtual void SetMark(int index, bool marked)
        {
            throw Missing("marks");
        }

        /// <summary>The rows of a list that are marked, from 0, in order.</summary>
        public virtual IReadOnlyList<int> GetMarks()
        {
            throw Missing("marks");
        }

        /// <summary>On a watch, shows a page from its top, whatever it was scrolled to.</summary>
        public virtual void ScrollToTop()
        {
            throw Missing("place it is scrolled to");
        }

        /// <summary>What is thrown for something the element does not have.</summary>
        protected ScreenException Missing(string property)
        {
            return new ScreenException($"{Kind} '{Id}' has no {property}.");
        }
    }
}
