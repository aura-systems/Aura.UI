/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Space around a layout element
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

namespace Aura.UI.Layout
{
    /// <summary>
    /// Space around an element (margin) or inside a container (padding), in pixels.
    /// </summary>
    public struct Thickness
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public Thickness(int left, int top, int right, int bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public int Horizontal => Left + Right;

        public int Vertical => Top + Bottom;
    }
}
