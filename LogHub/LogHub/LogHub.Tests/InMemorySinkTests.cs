using System;
using System.Collections.Generic;
using LogHub.Configuration;
using LogHub.Domain;
using LogHub.Sinks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Тесты нового приёмника лежат в новом файле: существующие тесты не правились.</summary>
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
    public void Registry_Discover_АвтоматическиНаходитПриёмникMemory()
    {
        var registry = SinkRegistry.Discover(typeof(SinkRegistry).Assembly);
        var settings = new LogHubSettings(new Dictionary<string, string> { ["sink"] = "memory" });

        var sink = registry.Create(settings);

        Assert.AreEqual(typeof(InMemorySink), sink.GetType());
    }
}
