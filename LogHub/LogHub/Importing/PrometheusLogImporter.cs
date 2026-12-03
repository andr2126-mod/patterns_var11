using System;
using System.Collections.Generic;
using System.Linq;
using LogHub.Composition;
using LogHub.Domain;
using LogHub.Parsing;
using LogHub.Sources;

namespace LogHub.Importing;

/// <summary>
/// Источник «prometheus» (вариант 11): текстовый формат экспорта метрик.
/// Переопределяет три шага: чтение (отсекает «# HELP», «# TYPE» и пустые строки), разбор и хук проверки —
/// отбрасывает сэмплы с меткой времени из будущего (у экспортёра уехали часы).
/// Остальные импортёры о хуке не знают: для них действует проверка по умолчанию.
/// </summary>
[ComponentName("prometheus")]
public sealed class PrometheusLogImporter : FileLogImporterBase
{
    private readonly PrometheusLineParser _parser;
    private readonly TimeProvider _time;

    public PrometheusLogImporter(ITextFileOpener opener, LogInput input, PrometheusLineParser parser, TimeProvider time)
        : base(opener, input)
    {
        _parser = parser;
        _time = time;
    }

    protected override IEnumerable<string> ReadRaw()
    {
        return base.ReadRaw().Where(line => !IsCommentOrBlank(line));
    }

    protected override bool TryParse(string raw, out LogRecord record)
    {
        return _parser.TryParse(raw, out record);
    }

    protected override bool Validate(LogRecord record)
    {
        return record.Date <= _time.GetUtcNow().UtcDateTime;
    }

    private static bool IsCommentOrBlank(string line)
    {
        var trimmed = line.TrimStart();
        return trimmed.Length == 0 || trimmed[0] == '#';
    }
}
