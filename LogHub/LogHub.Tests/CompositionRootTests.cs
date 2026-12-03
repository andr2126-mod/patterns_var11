using System;
using System.IO;
using LogHub.Composition;
using LogHub.Configuration;
using LogHub.Domain;
using LogHub.Importing;
using LogHub.Infrastructure;
using LogHub.Parsing;
using LogHub.Pipeline;
using LogHub.Sinks;
using LogHub.Sources;
using LogHub.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>
/// Маршрутизация и сборка графа объектов: из настроек выбираются приёмник и формат, контейнер создаёт всё
/// через конструкторы. Консоль, источник строк, соединение и файл подменены — внешний мир не затрагивается.
/// </summary>
[TestClass]
public class CompositionRootTests
{
    private static readonly string[] Lines =
    {
        "2026-01-15T10:00:00|Info|инфо",
        "2026-01-15T10:00:01|Error|ошибка",
    };

    private static ServiceCollection Services(IConfigService config, FakeConsole console = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConsoleOutput>(console ?? new FakeConsole());
        services.AddSingleton<ILogImporter>(new InMemoryLogImporter(Lines, new PipeDelimitedLogParser()));
        services.AddLogHub(config, new LogInput("не используется"), typeof(LogProcessor).Assembly);
        return services;
    }

    [TestMethod]
    public void Маршрут_Console_ЗаписиИдутВКонсоль()
    {
        var console = new FakeConsole();
        using var provider = Services(TestConfig.Standard("console"), console).BuildServiceProvider();

        var stats = provider.GetRequiredService<LogProcessor>().Run();

        Assert.AreEqual(2, stats.Written);
        Assert.AreEqual("текст: 2026-01-15 10:00:01 [Error] ошибка", console.Events[^2]);
    }

    [TestMethod]
    public void Маршрут_Memory_ЗаписиИдутВПамять()
    {
        using var provider = Services(TestConfig.Standard("memory")).BuildServiceProvider();

        provider.GetRequiredService<LogProcessor>().Run();

        var sink = (InMemorySink)provider.GetRequiredService<ILogSink>();
        Assert.AreEqual("2026-01-15 10:00:00 [Info] инфо|2026-01-15 10:00:01 [Error] ошибка", string.Join("|", sink.Lines));
    }

    [TestMethod]
    public void Маршрут_Database_ОткрываетСоединениеЗаписываетИЗакрываетПриОсвобождении()
    {
        var connection = new RecordingConnection();
        var services = new ServiceCollection();
        services.AddSingleton<IDatabaseConnection>(connection);
        services.AddSingleton<ILogImporter>(new InMemoryLogImporter(Lines, new PipeDelimitedLogParser()));
        services.AddLogHub(TestConfig.Standard("database"), new LogInput("x"), typeof(LogProcessor).Assembly);

        using (var provider = services.BuildServiceProvider())
        {
            provider.GetRequiredService<LogProcessor>().Run();
            Assert.IsFalse(connection.Closed);
        }

        Assert.AreEqual("open", connection.Calls[0]);
        Assert.AreEqual(3, connection.Calls.Count);
        Assert.IsTrue(connection.Closed);
    }

    [TestMethod]
    public void Маршрут_File_ПишетВПодменённыйWriterБезДиска()
    {
        var writer = new StringWriter();
        var services = new ServiceCollection();
        services.AddSingleton<TextWriter>(writer);
        services.AddSingleton<ILogImporter>(new InMemoryLogImporter(Lines, new PipeDelimitedLogParser()));
        services.AddLogHub(TestConfig.Standard("file", "csv"), new LogInput("x"), typeof(LogProcessor).Assembly);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<LogProcessor>().Run();

        Assert.AreEqual(
            "2026-01-15T10:00:00.0000000;Info;инфо" + Environment.NewLine +
            "2026-01-15T10:00:01.0000000;Error;ошибка" + Environment.NewLine,
            writer.ToString());
    }

    [TestMethod]
    public void Маршрут_НеизвестныйПриёмник_БросаетNotSupportedExceptionСИменем()
    {
        var ex = Check.Throws<NotSupportedException>(() => Services(TestConfig.Standard("telegram")));

        Assert.AreEqual("Приёмник 'telegram' не поддерживается", ex.Message);
    }

    [TestMethod]
    public void Формат_Json_Выбирается_ПоИмениИзНастроек()
    {
        var console = new FakeConsole();
        using var provider = Services(TestConfig.Standard("console", "json"), console).BuildServiceProvider();

        provider.GetRequiredService<LogProcessor>().Run();

        StringAssert.StartsWith(console.Events[1], "текст: {\"date\":");
    }

    [TestMethod]
    public void Формат_Неизвестный_ЗапаснойТолькоСообщение()
    {
        var console = new FakeConsole();
        using var provider = Services(TestConfig.Standard("console", "xml"), console).BuildServiceProvider();

        provider.GetRequiredService<LogProcessor>().Run();

        Assert.AreEqual("текст: инфо", console.Events[1]);
    }

    [TestMethod]
    public void MinSeverity_ИзНастроек_ОтсекаетЗаписиНижеПорога()
    {
        using var provider = Services(TestConfig.Standard("memory", "plain", "Error")).BuildServiceProvider();

        var stats = provider.GetRequiredService<LogProcessor>().Run();

        Assert.AreEqual(1, stats.Written);
        Assert.AreEqual(1, stats.Skipped);
    }

    [TestMethod]
    public void ПриёмникFile_НеСоздаётсяПокаНеЗапрошен()
    {
        var writerRequested = false;
        var services = new ServiceCollection();
        services.AddSingleton<TextWriter>(_ =>
        {
            writerRequested = true;
            return new StringWriter();
        });
        services.AddSingleton<IConsoleOutput>(new FakeConsole());
        services.AddSingleton<ILogImporter>(new InMemoryLogImporter(Lines, new PipeDelimitedLogParser()));
        services.AddLogHub(TestConfig.Standard("console"), new LogInput("x"), typeof(LogProcessor).Assembly);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<LogProcessor>().Run();

        Assert.IsFalse(writerRequested);
    }

    [TestMethod]
    public void Приёмник_Singleton_ВсеПотребителиПолучаютОдинЭкземпляр()
    {
        using var provider = Services(TestConfig.Standard("memory")).BuildServiceProvider();

        Assert.AreSame(provider.GetRequiredService<ILogSink>(), provider.GetRequiredService<ILogSink>());
    }

    [TestMethod]
    public void Профиль_ВыбираетПриёмникЧерезКонфигурациюИКонтейнер()
    {
        var files = new InMemoryConfigFiles()
            .Add("loghub.config", "profile=memory-profile")
            .Add("profiles/memory-profile.config", "sink=memory", "format=csv");
        var config = new ConfigService();
        new ConfigLoader(files, "loghub.config").LoadInto(config);

        using var provider = Services(config).BuildServiceProvider();

        Assert.AreEqual(typeof(InMemorySink), provider.GetRequiredService<ILogSink>().GetType());
    }

    [TestMethod]
    public void КонфигурацияВКонтейнере_ЭтоТотЖеЭкземплярЧтоВКорне()
    {
        var config = TestConfig.Standard("memory");
        using var provider = Services(config).BuildServiceProvider();

        Assert.AreSame(config, provider.GetRequiredService<IConfigService>());
    }

    [TestMethod]
    public void Фильтр_ИзНастроек_ПолучаетLogHubSettings()
    {
        using var provider = Services(TestConfig.Standard("memory", "plain", "Warning")).BuildServiceProvider();
        var filter = provider.GetRequiredService<LogHub.Filtering.ILogFilter>();

        Assert.IsFalse(filter.Passes(new LogRecord(DateTime.MinValue, "Info", "m")));
        Assert.IsTrue(filter.Passes(new LogRecord(DateTime.MinValue, "Warning", "m")));
    }
}
