using System;
using System.IO;
using LogHub.Composition;
using LogHub.Filtering;
using LogHub.Formatting;
using LogHub.Importing;
using LogHub.Parsing;
using LogHub.Pipeline;
using LogHub.Sinks;
using LogHub.Sources;
using LogHub.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Стратегия: подстановка ILogImporter в LogProcessor меняет результат без правки процессора.</summary>
[TestClass]
public class StrategyTests
{
    private static readonly string[] TextLines =
    {
        "2026-01-15T10:00:00|Info|a",
        "2026-01-15T10:00:01|Info|b",
        "2026-01-15T10:00:02|Info|c",
    };

    private static readonly string[] MixedLines =
    {
        "2026-01-15T10:00:00|Debug|низкий",
        "мусор",
        "2026-01-15T10:00:01|Error|высокий",
    };

    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static PipelineStats Process(ILogImporter importer, InMemorySink sink)
    {
        return new LogProcessor(importer, new MinSeverityFilter("Debug"), new RawMessageFormatter(), sink).Run();
    }

    [TestMethod]
    public void ПодменаСтратегии_МеняетРезультатПроцессора()
    {
        var textLines = new InMemoryLogImporter(TextLines, new PipeDelimitedLogParser());
        var time = new FixedTimeProvider(Now);
        var prometheus = new PrometheusLogImporter(
            new FakeTextFileOpener("up 1\nmem 5\n"), new LogInput("m"), new PrometheusLineParser(time), time);

        var first = new InMemorySink();
        var second = new InMemorySink();

        var resultA = Process(textLines, first);
        var resultB = Process(prometheus, second);

        Assert.AreEqual(3, resultA.Written);
        Assert.AreEqual(2, resultB.Written);
        Assert.AreEqual("a|b|c", string.Join("|", first.Lines));
        Assert.AreEqual("up 1|mem 5", string.Join("|", second.Lines));
    }

    [TestMethod]
    public void ПроцессорНеЗнаетОбИсточнике_ПринимаетЛюбуюРеализациюИнтерфейса()
    {
        var sink = new InMemorySink();

        var stats = Process(new ConstantImporter(), sink);

        Assert.AreEqual(1, stats.Written);
        Assert.AreEqual("константа", sink.Lines[0]);
    }

    [TestMethod]
    public void СтатистикаПропущенных_СкладываетОтброшенноеПриИмпортеИОтсеянноеФильтром()
    {
        var importer = new InMemoryLogImporter(MixedLines, new PipeDelimitedLogParser());

        var stats = new LogProcessor(importer, new MinSeverityFilter("Info"), new RawMessageFormatter(), new InMemorySink()).Run();

        Assert.AreEqual(1, stats.Written);
        Assert.AreEqual(2, stats.Skipped);
    }

    // ----- выбор стратегии настройкой «source», без if и switch -----

    private static ServiceCollection Services(string source, string text)
    {
        var config = TestConfig.Standard("memory");
        config.SetValue("source", source);

        var services = new ServiceCollection();
        services.AddSingleton<ITextFileOpener>(new FakeTextFileOpener(text));
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        services.AddLogHub(config, new LogInput("вход"), typeof(LogProcessor).Assembly);
        return services;
    }

    [TestMethod]
    public void Source_Text_КонтейнерСобираетТекстовыйИмпортёр()
    {
        using var provider = Services("text", "2026-01-15T10:00:00|Info|x\n").BuildServiceProvider();

        Assert.AreEqual(typeof(TextFileLogImporter), provider.GetRequiredService<ILogImporter>().GetType());
    }

    [TestMethod]
    public void Source_Prometheus_КонтейнерСобираетPrometheusИмпортёрИПроцессорРаботает()
    {
        using var provider = Services("prometheus", "# HELP up x\nup 1\n").BuildServiceProvider();

        var stats = provider.GetRequiredService<LogProcessor>().Run();

        Assert.AreEqual(typeof(PrometheusLogImporter), provider.GetRequiredService<ILogImporter>().GetType());
        Assert.AreEqual(1, stats.Written);
        Assert.AreEqual("2026-01-15 12:00:00 [Info] up 1", ((InMemorySink)provider.GetRequiredService<ILogSink>()).Lines[0]);
    }

    [TestMethod]
    public void Source_Неизвестный_БросаетNotSupportedExceptionСИменем()
    {
        var ex = Check.Throws<NotSupportedException>(() => Services("xml", string.Empty));

        Assert.AreEqual("Источник 'xml' не поддерживается", ex.Message);
    }

    [TestMethod]
    public void Source_ВстроенныеИмена_ТекстИPrometheusНайденыВСборке()
    {
        var names = new System.Collections.Generic.List<string>(
            ComponentCatalog.Names(typeof(ILogImporter).Assembly, typeof(ILogImporter)));

        CollectionAssert.Contains(names, "text");
        CollectionAssert.Contains(names, "prometheus");
    }

    private sealed class ConstantImporter : ILogImporter
    {
        public ImportResult Import()
        {
            return new ImportResult(
                new[] { new LogHub.Domain.LogRecord(DateTime.MinValue, "Info", "константа") }, 0);
        }
    }
}
