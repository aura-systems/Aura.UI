// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using Aura.UI.Skins;

namespace Aura.UI.Touch
{
    /// <summary>
    /// The pictures of a touch skin an app names: those of the commands of a bar, each a frame
    /// "button.command.delete" a layout names by its last part, and those of the rows of a list,
    /// each a frame "list.icon.folder".
    /// </summary>
    public static class SkinPictures
    {
        private const string CommandPrefix = "button.command.";
        private const string RowPrefix = "list.icon.";

        private static readonly string[] s_commands = ["new-folder", "select", "select-all", "sort", "delete", "rename", "cancel", "set-up", "refresh", "save", "add"];

        /// <summary>What ends the name of each picture's frame, in the order of <see cref="RowIcon"/> after None.</summary>
        private static readonly string[] s_rows = ["folder", "file", "document", "music", "picture", "text", "video", "app", "personalization", "time", "network", "wifi.weak", "wifi.fair", "wifi.strong"];

        /// <summary>The picture a command of that name has, null when there is none.</summary>
        public static Frame? OfCommand(string name)
        {
            for (int i = 0; i < s_commands.Length; i++)
            {
                if (s_commands[i] == name)
                {
                    return Theme.GetFrame(CommandPrefix + name);
                }
            }

            return null;
        }

        /// <summary>The picture of a row, null for <see cref="RowIcon.None"/>.</summary>
        public static Frame? OfRow(RowIcon icon)
        {
            int index = (int)icon - 1;
            return index < 0 || index >= s_rows.Length ? null : Theme.GetFrame(RowPrefix + s_rows[index]);
        }
    }
}
