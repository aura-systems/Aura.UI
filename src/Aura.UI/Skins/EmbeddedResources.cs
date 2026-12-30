// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

using System.IO;
using System.Text;

namespace Aura.UI.Skins
{
    /// <summary>
    /// The files the library embeds: the default skin and the icons.
    /// </summary>
    internal static class EmbeddedResources
    {
        private const string Prefix = "Aura.UI/";

        /// <summary>
        /// A file embedded in the library, by its path under Resources/ ("Themes/SuaveSheet.bmp").
        /// </summary>
        /// <exception cref="FileNotFoundException">No such embedded file.</exception>
        public static byte[] Read(string relativePath)
        {
            string name = Prefix + relativePath.Replace('\\', '/');
            Stream stream = typeof(EmbeddedResources).Assembly.GetManifestResourceStream(name)
                ?? throw new FileNotFoundException("Embedded resource not found: " + name, name);

            byte[] data = new byte[stream.Length];
            int offset = 0;

            // Read may return fewer bytes than asked for.
            while (offset < data.Length)
            {
                int read = stream.Read(data, offset, data.Length - offset);

                if (read <= 0)
                {
                    break;
                }

                offset += read;
            }

            stream.Dispose();

            if (offset != data.Length)
            {
                throw new EndOfStreamException("Embedded resource truncated: " + name);
            }

            return data;
        }

        /// <summary>
        /// An embedded text file, UTF-8 with its byte order mark removed (the skin has one, which
        /// the XML parser rejects).
        /// </summary>
        public static string ReadText(string relativePath)
        {
            byte[] bytes = Read(relativePath);
            int skip = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            return Encoding.UTF8.GetString(bytes, skip, bytes.Length - skip);
        }
    }
}
