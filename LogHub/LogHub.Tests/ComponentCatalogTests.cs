using System;
using System.Collections.Generic;
using LogHub.Composition;
using LogHub.Domain;
using LogHub.Formatting;
using LogHub.Sinks;
using LogHub.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class ComponentCatalogTests
{
    private static readonly System.Reflection.Assembly App = typeof(ILogSink).Assembly;

    [TestMethod]
    public void Find_ИзвестноеИмяПриёмника_ВозвращаетТип()
    {
        Assert.AreEqual(typeof(ConsoleSink), ComponentCatalog.Find(App, typeof(ILogSink), "console"));
    }

    [TestMethod]
    public void Find_НеизвестноеИмя_ВозвращаетNull()
    {
        Assert.IsNull(ComponentCatalog.Find(App, typeof(ILogSink), "telegram"));
    }

    [TestMethod]
    public void Find_ИмяВДругомРегистре_СчитаетсяНеизвестным()
    {
        Assert.IsNull(ComponentCatalog.Find(App, typeof(ILogSink), "Console"));
    }

    [TestMethod]
    public void Find_ИмяФорматтера_ВозвращаетТипФорматтера()
    {
        Assert.AreEqual(typeof(JsonFormatter), ComponentCatalog.Find(App, typeof(ILogFormatter), "json"));
    }

    [TestMethod]
    public void Find_КонтрактыНеСмешиваются_ИмяConsoleНеНайденоСредиФорматтеров()
    {
        Assert.IsNull(ComponentCatalog.Find(App, typeof(ILogFormatter), "console"));
    }

    [TestMethod]
    public void Names_Приёмники_СодержатВстроенные()
    {
        var names = new List<string>(ComponentCatalog.Names(App, typeof(ILogSink)));

        CollectionAssert.Contains(names, "console");
        CollectionAssert.Contains(names, "file");
        CollectionAssert.Contains(names, "database");
    }

    [TestMethod]
    public void Names_Форматтеры_СодержатЧетыреВстроенных()
    {
        var names = new List<string>(ComponentCatalog.Names(App, typeof(ILogFormatter)));

        CollectionAssert.Contains(names, "plain");
        CollectionAssert.Contains(names, "json");
        CollectionAssert.Contains(names, "csv");
        CollectionAssert.Contains(names, "raw");
    }

    [TestMethod]
    public void Find_ДваТипаСОдинаковымИменем_БросаетInvalidOperationException()
    {
        // В тестовой сборке два приёмника с одним именем «twin».
        var ex = Check.Throws<InvalidOperationException>(
            () => ComponentCatalog.Find(typeof(ComponentCatalogTests).Assembly, typeof(ILogSink), "twin"));

        StringAssert.Contains(ex.Message, "twin");
    }
}

/// <summary>Два приёмника с одним именем: нужны только для проверки обнаружения дубликатов.</summary>
[ComponentName("twin")]
public sealed class TwinSinkOne : ILogSink
{
    public void Write(LogRecord record, string text)
    {
        // Ничего не делает.
    }

    public void Dispose()
    {
        // Освобождать нечего.
    }
}

[ComponentName("twin")]
public sealed class TwinSinkTwo : ILogSink
{
    public void Write(LogRecord record, string text)
    {
        // Ничего не делает.
    }

    public void Dispose()
    {
        // Освобождать нечего.
    }
}
