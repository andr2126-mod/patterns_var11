using LogHub.Domain;

namespace LogHub.Formatting;

/// <summary>Превращает запись в текст. Имя формата — в атрибуте ComponentName (значение ключа «format»).</summary>
public interface ILogFormatter
{
    string Format(LogRecord record);
}
