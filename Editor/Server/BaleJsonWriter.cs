using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

public static class BaleJsonWriter
{
    private const int Indent = 2;

    public static string Write(BaleJsonObject json)
    {
        return WriteValue(json, 0) + "\n";
    }

    private static string WriteValue(object value, int depth)
    {
        switch (value)
        {
            case BaleJsonObject json:
                return Wrap('{', '}', json.Select(x => Quote(x.Key) + ": " + WriteValue(x.Value, depth + 1)).ToList(), depth);
            case List<object> list:
                return Wrap('[', ']', list.Select(x => WriteValue(x, depth + 1)).ToList(), depth);
            case long number:
                return number.ToString(CultureInfo.InvariantCulture);
            case string text:
                return Quote(text);
            case null:
                return Quote("");
            default:
                throw new ArgumentException("Cannot write " + value.GetType().Name);
        }
    }

    private static string Wrap(char open, char close, List<string> lines, int depth)
    {
        if (lines.Count == 0)
            return open.ToString() + close;

        string inner = new string(' ', (depth + 1) * Indent);
        return open + "\n" + inner + string.Join(",\n" + inner, lines) + "\n" + new string(' ', depth * Indent) + close;
    }

    private static string Quote(string text)
    {
        StringBuilder result = new StringBuilder("\"");
        foreach (char letter in text)
        {
            if (letter == '"' || letter == '\\')
                result.Append('\\').Append(letter);
            else if (letter == '\n')
                result.Append("\\n");
            else if (letter < ' ')
                result.Append("\\u").Append(((int)letter).ToString("x4"));
            else
                result.Append(letter);
        }

        return result.Append('"').ToString();
    }
}
