// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

namespace Aura.UI.Touch
{
    /// <summary>What the keys a column has under a field type. A phone has its keyboard for all of them.</summary>
    public enum FieldKeys
    {
        /// <summary>The field has no keys.</summary>
        None,

        /// <summary>Four numbers with a dot between two.</summary>
        Address,

        /// <summary>The hours and the minutes, a colon between them.</summary>
        Time,

        /// <summary>The day, the month and the year, with a slash between two.</summary>
        Date,

        /// <summary>The minutes and the seconds of a length of time, and its hours before them.</summary>
        Duration
    }
}
