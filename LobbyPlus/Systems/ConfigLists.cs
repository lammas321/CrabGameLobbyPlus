using BepInEx.Configuration;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LobbyPlus.Systems;

internal static class ConfigLists
{
    private const char ValueSeparator = ',';
    private const char LineSeparator = '\n';
    private const char LineBreakWithinParagraph = '\v';


    internal static void Register()
    {
        if (!TomlTypeConverter.CanConvert(typeof(string[])))
            TomlTypeConverter.AddConverter(typeof(string[]), new TypeConverter
            {
                ConvertToString = (values, _) => string.Join(", ", ((string[])values).Select(value => Escape(value.Trim())).Where(value => value.Length != 0)),
                ConvertToObject = (text, _) => Parse(text, ValueSeparator)
            });
    }


    internal static string[] ReadLines(string text)
        => Parse(text.Replace(LineBreakWithinParagraph, LineSeparator), LineSeparator);

    internal static string WriteLines(string[] values)
        => string.Join(LineSeparator, values.Select(EscapeLineBreaks));


    private static string[] Parse(string text, char separator)
    {
        List<string> values = [];
        StringBuilder value = new();
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] == separator)
            {
                values.Add(value.ToString().Trim());
                value.Clear();
            }
            else if (text[index] == '\\' && index + 1 < text.Length)
                value.Append(UnescapeCharacter(text[++index]));
            else
                value.Append(text[index]);
        }

        values.Add(value.ToString().Trim());
        return [.. values.Where(value => value.Length != 0)];
    }

    private static string Escape(string value)
        => EscapeLineBreaks(value).Replace(",", "\\,");

    private static string EscapeLineBreaks(string value)
        => value
            .Replace("\\", "\\\\")
            .Replace("\n", "\\n")
            .Replace("\r", "\\r");

    private static string UnescapeCharacter(char character)
        => character switch
        {
            'n' => "\n",
            'r' => "\r",
            '\\' or ',' => character.ToString(),
            _ => $"\\{character}"
        };
}