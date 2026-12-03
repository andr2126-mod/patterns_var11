using System.Collections.Generic;
using LogHub.Composition;
using LogHub.Domain;

namespace LogHub.Sinks;

/// <summary>
/// Приёмник «в памяти» (требование варианта 11): складывает отформатированные строки в список.
/// Нужен тестам и будущему окну агрегации метрик. Добавлен новым файлом — ни один существующий файл не менялся.
/// </summary>
[ComponentName("memory")]
public sealed class InMemorySink : ILogSink
{
    private readonly List<string> _lines = new();

    public IReadOnlyList<string> Lines => _lines;

    public void Write(LogRecord record, string text)
    {
        _lines.Add(text);
    }

    public void Dispose()
    {
        // Освобождать нечего: данные остаются доступными после закрытия.
    }
}
