using LogHub.Filtering;
using LogHub.Formatting;
using LogHub.Importing;
using LogHub.Sinks;

namespace LogHub.Pipeline;

/// <summary>
/// Контекст Стратегии: получает импортёр (ILogImporter) через конструктор и склеивает слои
/// импорт -> фильтрация -> форматирование -> запись. Не знает ни источника, ни формата входных данных.
/// Пропущенные = отброшенные при импорте + отсеянные фильтром.
/// Владение приёмником: закрывает его тот, кто его создал (контейнер).
/// </summary>
public sealed class LogProcessor
{
    private readonly ILogImporter _importer;
    private readonly ILogFilter _filter;
    private readonly ILogFormatter _formatter;
    private readonly ILogSink _sink;

    public LogProcessor(ILogImporter importer, ILogFilter filter, ILogFormatter formatter, ILogSink sink)
    {
        _importer = importer;
        _filter = filter;
        _formatter = formatter;
        _sink = sink;
    }

    public PipelineStats Run()
    {
        var imported = _importer.Import();
        var written = 0;
        var skipped = imported.Rejected;

        foreach (var record in imported.Records)
        {
            if (!_filter.Passes(record))
            {
                skipped++;
                continue;
            }

            _sink.Write(record, _formatter.Format(record));
            written++;
        }

        return new PipelineStats(written, skipped);
    }
}
