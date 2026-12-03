using LogHub.Composition;
using LogHub.Domain;

namespace LogHub.Formatting;

/// <summary>Только текст сообщения. Используется и как формат по умолчанию для неизвестного значения «format».</summary>
[ComponentName("raw")]
public sealed class RawMessageFormatter : ILogFormatter
{
    public string Format(LogRecord record)
    {
        return record.Message;
    }
}
