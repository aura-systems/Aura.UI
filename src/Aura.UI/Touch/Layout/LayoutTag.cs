// This code is licensed under the BSD 3-Clause license (see LICENSE for details)

#nullable enable

using System.Collections.Generic;
using System.IO;
using Aura.UI.Parser;

namespace Aura.UI.Touch.Layout
{
    /// <summary>
    /// An element of a layout file as it is read: its name, its attributes, what it holds. An
    /// attribute that is wrong, or that the element does not have, is an error that names the file.
    /// </summary>
    public sealed class LayoutTag
    {
        private readonly NanoXMLNode _node;
        private readonly string _file;

        /// <summary>The element's name ("Label").</summary>
        public string Name => _node.Name;

        /// <summary>The id the file gives the element, null for none.</summary>
        public string? Id => Text("id");

        internal LayoutTag(NanoXMLNode node, string file)
        {
            _node = node;
            _file = file;
        }

        /// <summary>The elements this one holds, in the file's order.</summary>
        internal List<LayoutTag> Children()
        {
            List<LayoutTag> children = [];
            foreach (NanoXMLNode child in _node.SubNodes)
            {
                children.Add(new LayoutTag(child, _file));
            }

            return children;
        }

        /// <summary>The value of an attribute, null when the element does not have it.</summary>
        public string? Text(string name)
        {
            return _node.GetAttribute(name)?.Value;
        }

        /// <summary>An attribute that is "true" or "false": false when the element does not have it.</summary>
        /// <exception cref="InvalidDataException">It is neither.</exception>
        public bool Flag(string name)
        {
            return Text(name) switch
            {
                "true" => true,
                null or "false" => false,
                string value => throw Error($"{name}=\"{value}\" is neither true nor false.")
            };
        }

        /// <summary>An attribute that is a number, 0 or more.</summary>
        /// <exception cref="InvalidDataException">It is none.</exception>
        public int Number(string name, int byDefault)
        {
            string? value = Text(name);
            if (value is null)
            {
                return byDefault;
            }

            if (!int.TryParse(value, out int number) || number < 0)
            {
                throw Error($"{name}=\"{value}\" is not a number.");
            }

            return number;
        }

        /// <summary>Refuses an attribute that is not one of these.</summary>
        /// <exception cref="InvalidDataException">The element has another.</exception>
        public void Allow(params string[] names)
        {
            foreach (NanoXMLAttribute attribute in _node.Attributes)
            {
                bool found = false;
                for (int i = 0; i < names.Length; i++)
                {
                    found |= names[i] == attribute.Name;
                }

                if (!found)
                {
                    throw Error($"<{Name}> has no attribute '{attribute.Name}'.");
                }
            }
        }

        /// <summary>Refuses anything in the element.</summary>
        /// <exception cref="InvalidDataException">The element holds another.</exception>
        internal void AllowNothingIn()
        {
            foreach (NanoXMLNode inner in _node.SubNodes)
            {
                throw Error($"<{inner.Name}> cannot be in a <{Name}>: a {Name} holds nothing.");
            }
        }

        /// <summary>What is thrown for a file that is wrong.</summary>
        public InvalidDataException Error(string message)
        {
            return new InvalidDataException($"{_file}: {message}");
        }
    }
}
