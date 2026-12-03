using System.Collections.Generic;
using System.IO;
using LogHub.Sources;

namespace LogHub.Importing;

/// <summary>
/// Общая часть файловых импортёров: открытие, построчное чтение и закрытие. Разбор строки (TryParse)
/// оставлен абстрактным — его определяет формат.
/// </summary>
public abstract class FileLogImporterBase : LogImporterBase
{
    private readonly ITextFileOpener _opener;
    private readonly LogInput _input;
    private TextReader _reader;

    protected FileLogImporterBase(ITextFileOpener opener, LogInput input)
    {
        _opener = opener;
        _input = input;
    }

    protected override void Open()
    {
        _reader = _opener.Open(_input.Path);
    }

    protected override IEnumerable<string> ReadRaw()
    {
        string line;
        while ((line = _reader.ReadLine()) != null)
        {
            yield return line;
        }
    }

    protected override void Close()
    {
        _reader.Dispose();
        _reader = null;
    }

    protected override void Release()
    {
        // Если чтение оборвалось исключением, Close не вызывался: освобождаем здесь.
        _reader?.Dispose();
        _reader = null;
    }
}
