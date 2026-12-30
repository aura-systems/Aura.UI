// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch.Layout
{
    /// <summary>
    /// What an app's code reaches of its own screen: the elements of its layout that have an id.
    /// The app draws nothing: the system draws the layout, and the code changes what the elements
    /// show. <see cref="ScreenLayout"/> is one.
    /// </summary>
    public interface IAppView
    {
        /// <summary>The element with that id in the layout, null when there is none.</summary>
        LayoutElement? Find(string id);

        /// <summary>
        /// Leaves the app's screen for the one it was opened from, once the app's code has
        /// returned, and the app ends, as it does when Back leaves its main page.
        /// </summary>
        void Leave();
    }
}
