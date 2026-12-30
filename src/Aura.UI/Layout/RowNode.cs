/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Row of a grid layout
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

namespace Aura.UI.Layout
{
    /// <summary>
    /// A row of a grid: its elements fill the grid's columns from the left, ColumnSpan columns each.
    /// The grid places them; hiding the row hides the whole line.
    /// </summary>
    public class RowNode : ContainerNode
    {
        public override void Measure()
        {
            // GridNode measures the cells, column by column.
        }

        public override void Arrange(int x, int y, int width, int height)
        {
            // GridNode places the cells, column by column.
        }
    }
}
