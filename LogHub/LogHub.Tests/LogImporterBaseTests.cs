using System;
using System.Collections.Generic;
using System.Reflection;
using LogHub.Domain;
using LogHub.Importing;
using LogHub.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Шаблонный метод: порядок шагов, невиртуальность скелета, хук, освобождение при ошибке.</summary>
[TestClass]
public class LogImporterBaseTests
{
    private const BindingFlags NonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly string[] TwoLines = { "a", "b" };
    private static readonly string[] GoodAndBad = { "a", "bad" };
    private static readonly string[] OneLine = { "a" };
    private static readonly string[] PipeLines = { "2026-01-15T10:00:00|Info|a", "2026-01-15T10:00:01|Error|b" };

    [TestMethod]
    public void Import_ВызываетШагиВПравильномПорядке()
    {
        var spy = new SpyImporter(TwoLines);

        spy.Import();

        Assert.AreEqual(
            "Open,ReadRaw,TryParse:a,Validate:a,TryParse:b,Validate:b,Close,Release",
            string.Join(",", spy.Steps));
    }

    [TestMethod]
    public void Import_ХукОтсекаетЗаписиИСчитаетИхОтброшенными()
    {
        var spy = new SpyImporter(TwoLines) { RejectInValidate = "b" };

        var result = spy.Import();

        Assert.AreEqual(1, result.Records.Count);
        Assert.AreEqual("a", result.Records[0].Message);
        Assert.AreEqual(1, result.Rejected);
    }

    [TestMethod]
    public void Import_НеразобраннаяСтрока_ХукНеВызываетсяДляНеё()
    {
        var spy = new SpyImporter(GoodAndBad) { UnparsableLine = "bad" };

        var result = spy.Import();

        Assert.AreEqual("Open,ReadRaw,TryParse:a,Validate:a,TryParse:bad,Close,Release", string.Join(",", spy.Steps));
        Assert.AreEqual(1, result.Rejected);
    }

    [TestMethod]
    public void Import_ИсключениеПриЧтении_РесурсыОсвобождаютсяИЗакрытиеНеВызывается()
    {
        var spy = new SpyImporter(OneLine) { ThrowInRead = true };

        Check.Throws<InvalidOperationException>(() => spy.Import());

        Assert.AreEqual("Release", spy.Steps[^1]);
        Assert.IsFalse(spy.Steps.Contains("Close"));
    }

    [TestMethod]
    public void Import_ПустойВвод_ПустойРезультат()
    {
        var result = new SpyImporter(Array.Empty<string>()).Import();

        Assert.AreEqual(0, result.Records.Count);
        Assert.AreEqual(0, result.Rejected);
    }

    [TestMethod]
    public void ШаблонныйМетод_Import_НеВиртуальный()
    {
        // Import реализует интерфейс, поэтому в IL помечен virtual final: переопределить его нельзя.
        var method = typeof(LogImporterBase).GetMethod("Import");
        var overridable = method.IsVirtual && !method.IsFinal;

        Assert.IsFalse(overridable);
    }

    [TestMethod]
    public void Шаги_ЗащищённыеВНаследниках()
    {
        Assert.IsTrue(typeof(LogImporterBase).GetMethod("ReadRaw", NonPublic).IsFamily);
        Assert.IsTrue(typeof(LogImporterBase).GetMethod("TryParse", NonPublic).IsFamily);
        Assert.IsTrue(typeof(LogImporterBase).GetMethod("Validate", NonPublic).IsFamily);
    }

    [TestMethod]
    public void ХукПоУмолчанию_ИмпортёрыБезПереопределения_ПринимаютВсеРазобранныеЗаписи()
    {
        var importer = new InMemoryLogImporter(
            PipeLines,
            new LogHub.Parsing.PipeDelimitedLogParser());

        var result = importer.Import();

        Assert.AreEqual(2, result.Records.Count);
        Assert.AreEqual(0, result.Rejected);
    }

    [TestMethod]
    public void Хук_ПереопределяетТолькоPrometheusИмпортёр_ОстальныеИспользуютБазовый()
    {
        Assert.AreEqual(typeof(LogImporterBase), typeof(InMemoryLogImporter).GetMethod("Validate", NonPublic).DeclaringType);
        Assert.AreEqual(typeof(LogImporterBase), typeof(TextFileLogImporter).GetMethod("Validate", NonPublic).DeclaringType);
        Assert.AreEqual(typeof(PrometheusLogImporter), typeof(PrometheusLogImporter).GetMethod("Validate", NonPublic).DeclaringType);
    }

    [TestMethod]
    public void Наследники_НеПереопределяютВсеШаги_InMemoryНеЗнаетПроOpenИClose()
    {
        Assert.AreEqual(typeof(LogImporterBase), typeof(InMemoryLogImporter).GetMethod("Open", NonPublic).DeclaringType);
        Assert.AreEqual(typeof(LogImporterBase), typeof(InMemoryLogImporter).GetMethod("Close", NonPublic).DeclaringType);
        Assert.AreEqual(typeof(FileLogImporterBase), typeof(TextFileLogImporter).GetMethod("Open", NonPublic).DeclaringType);
    }

    /// <summary>Шпион: пишет, какие шаги и в каком порядке вызвал скелет.</summary>
    private sealed class SpyImporter : LogImporterBase
    {
        private readonly IReadOnlyList<string> _lines;

        public SpyImporter(IReadOnlyList<string> lines)
        {
            _lines = lines;
        }

        public List<string> Steps { get; } = new();

        public string RejectInValidate { get; init; }

        public string UnparsableLine { get; init; }

        public bool ThrowInRead { get; init; }

        protected override void Open()
        {
            Steps.Add("Open");
        }

        protected override IEnumerable<string> ReadRaw()
        {
            Steps.Add("ReadRaw");
            if (ThrowInRead)
            {
                throw new InvalidOperationException("сбой чтения");
            }

            return _lines;
        }

        protected override bool TryParse(string raw, out LogRecord record)
        {
            Steps.Add("TryParse:" + raw);
            record = raw == UnparsableLine ? null : new LogRecord(DateTime.MinValue, "Info", raw);
            return record != null;
        }

        protected override bool Validate(LogRecord record)
        {
            Steps.Add("Validate:" + record.Message);
            return record.Message != RejectInValidate;
        }

        protected override void Close()
        {
            Steps.Add("Close");
        }

        protected override void Release()
        {
            Steps.Add("Release");
        }
    }
}
