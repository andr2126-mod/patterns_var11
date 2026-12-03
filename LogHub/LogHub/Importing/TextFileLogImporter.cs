using LogHub.Composition;
using LogHub.Domain;
using LogHub.Parsing;
using LogHub.Sources;

namespace LogHub.Importing;

/// <summary>Источник «text»: файл со строками «дата|уровень|сообщение». Переопределяет только разбор строки.</summary>
[ComponentName("text")]
public sealed class TextFileLogImporter : FileLogImporterBase
{
    private readonly ILogParser _parser;

    public TextFileLogImporter(ITextFileOpener opener, LogInput input, ILogParser parser)
        : base(opener, input)
    {
        _parser = parser;
    }

    protected override bool TryParse(string raw, out LogRecord record)
    {
        return _parser.TryParse(raw, out record);
    }
}
