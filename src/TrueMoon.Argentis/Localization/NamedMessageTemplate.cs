using System.Globalization;
using System.Text;

namespace TrueMoon.Argentis.Localization;

internal sealed class NamedMessageTemplate(CompositeFormat formatting, string[] names)
{
    internal static NamedMessageTemplate Parse(string template)
    {
        var format = new StringBuilder(template.Length);
        var arguments = new List<string>();
        for (var index = 0; index < template.Length; index++)
        {
            var character = template[index];
            if (character is not ('{' or '}'))
            {
                format.Append(character);
                continue;
            }
            if (index + 1 < template.Length && template[index + 1] == character)
            {
                format.Append(character, 2);
                index++;
                continue;
            }
            if (character == '}') throw new FormatException($"Unmatched closing brace at position {index + 1}.");
            var end = template.IndexOf('}', index + 1);
            if (end < 0) throw new FormatException($"Unclosed argument at position {index + 1}.");
            var name = template[(index + 1)..end];
            if (name.Length == 0 || !(char.IsAsciiLetter(name[0]) || name[0] == '_') ||
                name.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch != '_'))
                throw new FormatException($"Invalid argument name '{name}' at position {index + 1}.");

            var position = arguments.IndexOf(name);
            if (position < 0)
            {
                position = arguments.Count;
                arguments.Add(name);
            }
            format.Append('{').Append(position.ToString(CultureInfo.InvariantCulture)).Append('}');
            index = end;
        }
        if (arguments.Count == 0) throw new FormatException("Expected at least one named argument.");
        return new(CompositeFormat.Parse(format.ToString()), arguments.ToArray());
    }

    internal bool HasSameArguments(NamedMessageTemplate other) =>
        names.Length == other.Names.Length && names.All(other.Names.Contains);

    private string[] Names => names;
    internal string ArgumentList => string.Join(", ", names);

    internal string Format(CultureInfo culture, IReadOnlyDictionary<string, object?>? arguments)
    {
        var values = new object?[names.Length];
        for (var index = 0; index < names.Length; index++)
            if (arguments == null || !arguments.TryGetValue(names[index], out values[index]))
                throw new FormatException($"Missing argument '{names[index]}'.");
        return string.Format(culture, formatting, values);
    }
}
