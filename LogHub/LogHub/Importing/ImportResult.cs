using System.Collections.Generic;
using LogHub.Domain;

namespace LogHub.Importing;

/// <summary>Итог импорта: разобранные и прошедшие проверку записи и число отброшенных строк.</summary>
public sealed record ImportResult(IReadOnlyList<LogRecord> Records, int Rejected);
