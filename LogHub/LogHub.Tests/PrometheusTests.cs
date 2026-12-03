using System;
using LogHub.Importing;
using LogHub.Parsing;
using LogHub.Sources;
using LogHub.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Вариант 11: формат метрик Prometheus — разбор строки и импортёр с хуком проверки.</summary>
[TestClass]
public class PrometheusTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static long Ms(int hour)
    {
        return new DateTimeOffset(2026, 1, 15, hour, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
    }

    private static PrometheusLineParser Parser()
    {
        return new PrometheusLineParser(new FixedTimeProvider(Now));
    }

    // ----- разбор строки -----

    [TestMethod]
    public void Parser_МеткиЗначениеИВремя_РазбираетВсёВЗапись()
    {
        var ok = Parser().TryParse("http_requests_total{method=\"post\",code=\"200\"} 1027 1395066363000", out var record);

        Assert.IsTrue(ok);
        Assert.AreEqual("http_requests_total{method=\"post\",code=\"200\"} 1027", record.Message);
        Assert.AreEqual(new DateTime(2014, 3, 17, 14, 26, 3, DateTimeKind.Utc), record.Date);
        Assert.AreEqual("Info", record.Severity);
    }

    [TestMethod]
    public void Parser_БезМетокИВремени_ВремяБерётсяИзЧасов()
    {
        var ok = Parser().TryParse("up 1", out var record);

        Assert.IsTrue(ok);
        Assert.AreEqual("up 1", record.Message);
        Assert.AreEqual(Now.UtcDateTime, record.Date);
    }

    [TestMethod]
    public void Parser_СпециальныеЗначения_NaNИБесконечностиДопустимы()
    {
        Assert.IsTrue(Parser().TryParse("m NaN", out _));
        Assert.IsTrue(Parser().TryParse("m +Inf", out _));
        Assert.IsTrue(Parser().TryParse("m -Inf", out _));
    }

    [TestMethod]
    public void Parser_ЭкранированиеВЗначенииМетки_СохраняетсяВСообщении()
    {
        var ok = Parser().TryParse("m{path=\"a\\\"b\\\\c\"} 1", out var record);

        Assert.IsTrue(ok);
        Assert.AreEqual("m{path=\"a\\\"b\\\\c\"} 1", record.Message);
    }

    [TestMethod]
    public void Parser_ЗавершающаяЗапятаяВМетках_Допустима()
    {
        var ok = Parser().TryParse("m{a=\"1\",} 2", out var record);

        Assert.IsTrue(ok);
        Assert.AreEqual("m{a=\"1\"} 2", record.Message);
    }

    [TestMethod]
    public void Parser_ПробелыПередЗначением_Допустимы()
    {
        Assert.IsTrue(Parser().TryParse("  up   1  ", out _));
    }

    [TestMethod]
    public void Parser_НекорректныеСтроки_ВозвращаютFalse()
    {
        Assert.IsFalse(Parser().TryParse("1bad 3", out _));          // имя не может начинаться с цифры
        Assert.IsFalse(Parser().TryParse("onlyname", out _));        // нет значения
        Assert.IsFalse(Parser().TryParse("m abc", out _));           // значение не число
        Assert.IsFalse(Parser().TryParse("m{a=\"1\" 3", out _));     // не закрыты метки
        Assert.IsFalse(Parser().TryParse("m{a=1} 3", out _));        // значение метки без кавычек
        Assert.IsFalse(Parser().TryParse("m 1 2 3", out _));         // лишний токен
        Assert.IsFalse(Parser().TryParse("m 1 notatime", out _));    // время не число
        Assert.IsFalse(Parser().TryParse(string.Empty, out _));
    }

    // ----- импортёр -----

    private static PrometheusLogImporter Importer(FakeTextFileOpener opener)
    {
        var time = new FixedTimeProvider(Now);
        return new PrometheusLogImporter(opener, new LogInput("metrics.prom"), new PrometheusLineParser(time), time);
    }

    private static string Sample()
    {
        return string.Join(
            "\n",
            "# HELP up Whether the target is up.",
            "# TYPE up gauge",
            $"up{{job=\"api\"}} 1 {Ms(10)}",
            $"up{{job=\"db\"}} 0 {Ms(11)}",
            "это не метрика",
            $"up{{job=\"future\"}} 1 {Ms(13)}",
            string.Empty);
    }

    [TestMethod]
    public void Importer_КомментарииИПустыеСтрокиПропускаются_НеСчитаютсяОтброшенными()
    {
        var result = Importer(new FakeTextFileOpener("# HELP x\n# TYPE x gauge\n\nup 1\n")).Import();

        Assert.AreEqual(1, result.Records.Count);
        Assert.AreEqual(0, result.Rejected);
    }

    [TestMethod]
    public void Importer_Хук_ОтбрасываетСэмплыСМеткойВремениИзБудущего()
    {
        var result = Importer(new FakeTextFileOpener(Sample())).Import();

        // Приняты api и db; отброшены нераспознанная строка и сэмпл из будущего (13:00 при «сейчас» 12:00).
        Assert.AreEqual(2, result.Records.Count);
        Assert.AreEqual(2, result.Rejected);
        Assert.AreEqual("up{job=\"api\"} 1", result.Records[0].Message);
    }

    [TestMethod]
    public void Importer_ОткрываетУказанныйФайлИЗакрываетЧитателя()
    {
        var opener = new FakeTextFileOpener(Sample());

        Importer(opener).Import();

        Assert.AreEqual("metrics.prom", opener.OpenedPath);
        Assert.IsTrue(opener.Reader.Disposed);
    }

    [TestMethod]
    public void TextImporter_ЧитаетСтрокиФайлаИЗакрываетЧитателя()
    {
        var opener = new FakeTextFileOpener("2026-01-15T10:00:00|Info|a\nмусор\n2026-01-15T10:00:01|Error|b\n");
        var importer = new TextFileLogImporter(opener, new LogInput("app.log"), new PipeDelimitedLogParser());

        var result = importer.Import();

        Assert.AreEqual(2, result.Records.Count);
        Assert.AreEqual(1, result.Rejected);
        Assert.AreEqual("app.log", opener.OpenedPath);
        Assert.IsTrue(opener.Reader.Disposed);
    }
}
