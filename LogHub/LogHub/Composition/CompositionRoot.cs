using System;
using System.IO;
using System.Reflection;
using LogHub.Configuration;
using LogHub.Filtering;
using LogHub.Formatting;
using LogHub.Importing;
using LogHub.Infrastructure;
using LogHub.Parsing;
using LogHub.Pipeline;
using LogHub.Sinks;
using LogHub.Sources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LogHub.Composition;

/// <summary>
/// Композиционный корень (вместе с Program): единственное место, где решается,
/// какая реализация стоит за каким интерфейсом. Остальной код получает зависимости через конструктор.
/// Здесь же из настроек выбираются приёмник и формат — по имени, без switch.
/// Через TryAdd регистрации можно заранее подменить: тест кладёт свою консоль или свой источник строк.
/// </summary>
public static class CompositionRoot
{
    public static IServiceCollection AddLogHub(
        this IServiceCollection services,
        IConfigService config,
        LogInput input,
        Assembly assembly)
    {
        var settings = new LogHubSettings(config);

        services.TryAddSingleton(config);
        services.TryAddSingleton(settings);
        services.TryAddSingleton(input);

        services.TryAddSingleton<IConsoleOutput, SystemConsole>();
        services.TryAddSingleton<IDatabaseConnection, StubDatabaseConnection>();

        // Для приёмника «file»: создаётся только если приёмник действительно запрошен.
        services.TryAddSingleton<TextWriter>(_ => new StreamWriter(LogFileName.For(DateTime.Now), append: true));

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ITextFileOpener, DiskTextFileOpener>();
        services.TryAddSingleton<ILogParser, PipeDelimitedLogParser>();
        services.TryAddSingleton<PrometheusLineParser>();
        services.TryAddSingleton<ILogFilter, MinSeverityFilter>();
        services.TryAddSingleton<LogProcessor>();

        // Стратегия импорта: реализацию выбирает настройка «source» (text, prometheus, ...), без if и switch.
        var importerType = ComponentCatalog.Find(assembly, typeof(ILogImporter), settings.Source)
            ?? throw new NotSupportedException($"Источник '{settings.Source}' не поддерживается");
        services.TryAddSingleton(typeof(ILogImporter), importerType);

        var sinkType = ComponentCatalog.Find(assembly, typeof(ILogSink), settings.Sink)
            ?? throw new NotSupportedException($"Приёмник '{settings.Sink}' не поддерживается");
        services.TryAddSingleton(typeof(ILogSink), sinkType);

        // Неизвестный формат — запасной «только сообщение», как ветка default в исходном модуле.
        var formatterType = ComponentCatalog.Find(assembly, typeof(ILogFormatter), settings.Format)
            ?? typeof(RawMessageFormatter);
        services.TryAddSingleton(typeof(ILogFormatter), formatterType);

        return services;
    }
}
