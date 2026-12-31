// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch
{
    /// <summary>
    /// What a field holds, for a watch to have it typed or picked. A phone has its keyboard for all
    /// of them. The order is the one of the "field-keys" enum the apps are built with
    /// (apps/sdk/wit/pegasi.wit in GlieseOS): a kind is added at the end.
    /// </summary>
    public enum FieldKeys
    {
        /// <summary>A text, which a watch only shows.</summary>
        None,

        /// <summary>Four numbers with a dot between two: a watch has keys for it.</summary>
        Address,

        /// <summary>The hours and the minutes, a colon between them. A watch has its numbers picked, as those that follow.</summary>
        Time,

        /// <summary>The day, the month and the year, with a slash between two.</summary>
        Date,

        /// <summary>The minutes and the seconds of a length of time, and its hours before them.</summary>
        Duration,

        /// <summary>A password: letters, digits and signs, as they are typed. A watch has a small keyboard for it, and a phone's does not start on a capital.</summary>
        Password
    }
}
