using System;
using System.Globalization;

namespace LogHub.Sinks;

/// <summary>Правило имени файла журнала: «logs-ГГГГММДД.txt». Чистая функция, проверяется тестом без диска.</summary>
public static class LogFileName
{
    public static string For(DateTime now)
    {
        return $"logs-{now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.txt";
    }
}
