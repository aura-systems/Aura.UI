/*
* PROJECT:          Aura Operating System Development
* CONTENT:          Where a layout element sits
* PROGRAMMERS:      Valentin Charbonnier <valentinbreiz@gmail.com>
*/

namespace Aura.UI.Layout
{
    /// <summary>
    /// Where an element sits in the space its container gives it. Stretch resizes it to fill that space.
    /// </summary>
    public enum Alignment
    {
        Start,
        Center,
        End,
        Stretch
    }
}
