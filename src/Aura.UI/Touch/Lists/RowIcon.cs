// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Components;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The picture on the left of a row of a list, as an app's code names it. The order is the one
    /// of the "row-icon" enum the apps of PegasiOS and GlieseOS are built with
    /// (apps/sdk/wit/pegasi.wit in PegasiOS): a picture is added at the end.
    /// </summary>
    public enum RowIcon
    {
        None,
        Folder,

        /// <summary>A file that is none of the kinds after it.</summary>
        File,
        Document,
        Music,
        Picture,
        Text,
        Video,
        App,

        /// <summary>A painter's palette: the system's colors.</summary>
        Personalization,

        /// <summary>A clock: the date and the time.</summary>
        Time,

        /// <summary>The globe: the network.</summary>
        Network,

        /// <summary>A WiFi network, by how strong it is heard: a dot under one arc, then two, then all three of them, the last ones dim.</summary>
        WifiWeak,
        WifiFair,
        WifiStrong
    }
}
