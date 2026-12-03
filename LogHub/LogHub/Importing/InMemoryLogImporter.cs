using System.Collections.Generic;
using LogHub.Domain;
using LogHub.Parsing;

namespace LogHub.Importing;

/// <summary>
/// Источник «в памяти» (обязателен по заданию): без него тесты пришлось бы писать с файлами.
/// Открывать и закрывать нечего, поэтому Open, Close и Release не переопределяются.
/// Не имеет имени в конфигурации: из командной строки данных в памяти нет.
/// </summary>
public sealed class InMemoryLogImporter : LogImporterBase
{
    private readonly IEnumerable<string> _lines;
    private readonly ILogParser _parser;

    public InMemoryLogImporter(IEnumerable<string> lines, ILogParser parser)
    {
        _lines = lines;
        _parser = parser;
    }

    protected override IEnumerable<string> ReadRaw()
    {
        return _lines;
    }

    protected override bool TryParse(string raw, out LogRecord record)
    {
        return _parser.TryParse(raw, out record);
    }
}
