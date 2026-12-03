using System.Globalization;
using LogHub.Composition;
using LogHub.Domain;

namespace LogHub.Formatting;

/// <summary>Формат «дата;уровень;сообщение». Кавычки и разделители в сообщении не экранируются (как в исходном модуле).</summary>
[ComponentName("csv")]
public sealed class CsvFormatter : ILogFormatter
{
    public string Format(LogRecord record)
    {
        var date = record.Date.ToString("O", CultureInfo.InvariantCulture);
        return $"{date};{record.Severity};{record.Message}";
    }
}
