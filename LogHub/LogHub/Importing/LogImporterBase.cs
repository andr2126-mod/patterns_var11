using System.Collections.Generic;
using LogHub.Domain;

namespace LogHub.Importing;

/// <summary>
/// Шаблонный метод: общий скелет импорта «открыть -> прочитать -> разобрать -> (проверить) -> закрыть -> освободить».
/// Сам Import() невиртуальный: порядок шагов менять нельзя. Наследники переопределяют шаги.
/// Абстрактные шаги: ReadRaw и TryParse. Хук: Validate (по умолчанию пропускает всё).
/// Open, Close и Release — пустые заготовки, которые переопределяют только те, кому есть что открывать и закрывать.
/// Отличие от Стратегии (ILogImporter): здесь меняется отдельный шаг при неизменном скелете, на этапе компиляции.
/// </summary>
public abstract class LogImporterBase : ILogImporter
{
    public ImportResult Import()
    {
        var records = new List<LogRecord>();
        var rejected = 0;

        Open();
        try
        {
            foreach (var raw in ReadRaw())
            {
                if (!TryParse(raw, out var record) || !Validate(record))
                {
                    rejected++;
                    continue;
                }

                records.Add(record);
            }

            Close();
        }
        finally
        {
            Release();
        }

        return new ImportResult(records, rejected);
    }

    /// <summary>Шаг 1. Открыть источник. По умолчанию ничего не делает.</summary>
    protected virtual void Open()
    {
    }

    /// <summary>Шаг 2 (абстрактный). Отдать сырые строки.</summary>
    protected abstract IEnumerable<string> ReadRaw();

    /// <summary>Шаг 3 (абстрактный). Разобрать строку; false — строка не разобралась.</summary>
    protected abstract bool TryParse(string raw, out LogRecord record);

    /// <summary>Хук: дополнительная проверка уже разобранной записи. По умолчанию — всё допустимо.</summary>
    protected virtual bool Validate(LogRecord record)
    {
        return true;
    }

    /// <summary>Шаг 4. Закрыть источник после успешного чтения. По умолчанию ничего не делает.</summary>
    protected virtual void Close()
    {
    }

    /// <summary>Шаг 5. Освободить ресурсы; вызывается всегда, и при ошибке тоже (блок finally).</summary>
    protected virtual void Release()
    {
    }
}
