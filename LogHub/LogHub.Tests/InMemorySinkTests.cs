using System;
using LogHub.Composition;
using LogHub.Sources;
using LogHub.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using LogHub.Domain;
using LogHub.Sinks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Тесты приёмника in-memory (добавлен в ЛР 4 отдельным коммитом, только новыми файлами).</summary>
[TestClass]
public class InMemorySinkTests
{
    [TestMethod]
    public void Write_СохраняетТекстыВПорядкеЗаписи()
    {
        var sink = new InMemorySink();
        var record = new LogRecord(new DateTime(2026, 1, 15), "Info", "m");

        sink.Write(record, "первая");
        sink.Write(record, "вторая");

        Assert.AreEqual("первая|вторая", string.Join("|", sink.Lines));
    }

    [TestMethod]
    public void КомпозиционныйКорень_АвтоматическиНаходитПриёмникMemory()
    {
        var services = new ServiceCollection();
        services.AddLogHub(TestConfig.Standard("memory"), new LogInput("не используется"), typeof(InMemorySink).Assembly);

        using var provider = services.BuildServiceProvider();
        var sink = provider.GetRequiredService<ILogSink>();

        Assert.AreEqual(typeof(InMemorySink), sink.GetType());
    }
}
