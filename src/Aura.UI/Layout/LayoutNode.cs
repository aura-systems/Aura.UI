/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Layout element base class
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

namespace Aura.UI.Layout
{
    /// <summary>
    /// An element of a layout file: a component (ComponentNode) or a container placing its children
    /// (StackNode, GridNode). Placing runs in two passes, as in WPF: Measure computes the size each
    /// element wants, then Arrange gives it its place, in window coordinates.
    /// </summary>
    public abstract class LayoutNode
    {
        /// <summary>
        /// Width or Height given by the content.
        /// </summary>
        public const int Auto = -1;

        /// <summary>
        /// Width or Height taking the space left in a stack.
        /// </summary>
        public const int Star = -2;

        public string Id;
        public Thickness Margin;
        public int Width = Auto;
        public int Height = Auto;
        public Alignment HorizontalAlignment = Alignment.Start;
        public Alignment VerticalAlignment = Alignment.Center;
        public int ColumnSpan = 1;

        /// <summary>
        /// Position in the window's content area (x, y attributes). A positioned element is out of
        /// the flow of the window's elements; a missing coordinate centers it on that axis.
        /// </summary>
        public int? X;
        public int? Y;

        /// <summary>
        /// Size wanted by the last Measure, margin included.
        /// </summary>
        public int DesiredWidth { get; protected set; }
        public int DesiredHeight { get; protected set; }

        public bool IsPositioned => X.HasValue || Y.HasValue;

        /// <summary>
        /// A hidden element takes no space: the elements after it move up.
        /// </summary>
        public abstract bool Visible { get; set; }

        public abstract void Measure();

        /// <summary>
        /// Places the element in a slot (window coordinates, margin included). Measure runs first.
        /// </summary>
        public abstract void Arrange(int x, int y, int width, int height);
    }
}
