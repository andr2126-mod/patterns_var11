using System;
using System.Globalization;
using System.Text;
using LogHub.Domain;

namespace LogHub.Parsing;

/// <summary>
/// Разбирает строку текстового формата Prometheus: «имя{метка="значение",...} значение [метка_времени_мс]».
/// Строки-комментарии (# HELP, # TYPE) сюда не попадают: их отсекает импортёр.
/// Запись: дата — метка времени (или текущее время, если её нет), уровень — Info,
/// сообщение — «имя{метки} значение». Причина изменения — формат Prometheus (вариант 11).
/// </summary>
public sealed class PrometheusLineParser : ILogParser
{
    private readonly TimeProvider _time;

    public PrometheusLineParser(TimeProvider time)
    {
        _time = time;
    }

    public bool TryParse(string line, out LogRecord record)
    {
        record = null;
        var text = line.Trim();
        var pos = 0;

        var name = ReadName(text, ref pos);
        if (name.Length == 0)
        {
            return false;
        }

        var labels = string.Empty;
        if (pos < text.Length && text[pos] == '{')
        {
            if (!TryReadLabels(text, ref pos, out labels))
            {
                return false;
            }
        }

        var rest = text[pos..].Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (rest.Length is < 1 or > 2 || !IsValue(rest[0]))
        {
            return false;
        }

        DateTime date;
        if (rest.Length == 2)
        {
            if (!long.TryParse(rest[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var millis)
                || millis < DateTimeOffset.MinValue.ToUnixTimeMilliseconds()
                || millis > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
            {
                return false;
            }

            date = DateTimeOffset.FromUnixTimeMilliseconds(millis).UtcDateTime;
        }
        else
        {
            date = _time.GetUtcNow().UtcDateTime;
        }

        record = new LogRecord(date, "Info", $"{name}{labels} {rest[0]}");
        return true;
    }

    private static string ReadName(string text, ref int pos)
    {
        var start = pos;
        while (pos < text.Length && IsNameChar(text[pos], pos == start))
        {
            pos++;
        }

        return text[start..pos];
    }

    private static bool IsNameChar(char c, bool first)
    {
        return char.IsAsciiLetter(c) || c == '_' || c == ':' || (!first && char.IsAsciiDigit(c));
    }

    // Читает «{k="v",k2="v2"}» и возвращает его в каноничном виде; поддерживает \\, \" и \n в значениях.
    private static bool TryReadLabels(string text, ref int pos, out string labels)
    {
        labels = string.Empty;
        var result = new StringBuilder("{");
        pos++;
        var first = true;

        while (true)
        {
            while (pos < text.Length && text[pos] == ' ')
            {
                pos++;
            }

            if (pos >= text.Length)
            {
                return false;
            }

            if (text[pos] == '}')
            {
                pos++;
                break;
            }

            var key = ReadName(text, ref pos);
            if (key.Length == 0 || pos + 1 >= text.Length || text[pos] != '=' || text[pos + 1] != '"')
            {
                return false;
            }

            pos += 2;
            var value = new StringBuilder();
            var closed = false;
            while (pos < text.Length)
            {
                var c = text[pos++];
                if (c == '\\' && pos < text.Length)
                {
                    var next = text[pos++];
                    value.Append(next == 'n' ? '\n' : next);
                }
                else if (c == '"')
                {
                    closed = true;
                    break;
                }
                else
                {
                    value.Append(c);
                }
            }

            if (!closed)
            {
                return false;
            }

            if (!first)
            {
                result.Append(',');
            }

            first = false;
            result.Append(key).Append("=\"").Append(value.ToString().Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n")).Append('"');

            while (pos < text.Length && text[pos] == ' ')
            {
                pos++;
            }

            if (pos < text.Length && text[pos] == ',')
            {
                pos++;
            }
        }

        labels = result.Append('}').ToString();
        return true;
    }

    private static bool IsValue(string token)
    {
        return token.Equals("NaN", StringComparison.OrdinalIgnoreCase)
            || token.Equals("+Inf", StringComparison.OrdinalIgnoreCase)
            || token.Equals("-Inf", StringComparison.OrdinalIgnoreCase)
            || token.Equals("Inf", StringComparison.OrdinalIgnoreCase)
            || double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }
}
