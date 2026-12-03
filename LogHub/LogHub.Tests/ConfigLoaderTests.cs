using System.Collections.Generic;
using System.IO;
using LogHub.Configuration;
using LogHub.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

[TestClass]
public class ConfigLoaderTests
{
    private static ConfigService Load(InMemoryConfigFiles files, string path = "loghub.config")
    {
        var config = new ConfigService();
        new ConfigLoader(files, path).LoadInto(config);
        return config;
    }

    [TestMethod]
    public void LoadInto_НетФайла_ЗначенияПоУмолчанию()
    {
        var settings = new LogHubSettings(Load(new InMemoryConfigFiles()));

        Assert.AreEqual("console", settings.Sink);
        Assert.AreEqual("Info", settings.MinSeverity);
        Assert.AreEqual("plain", settings.Format);
        Assert.AreEqual("local", settings.Connection);
        Assert.AreEqual("text", settings.Source);
    }

    [TestMethod]
    public void LoadInto_ЧастичныйФайл_ОстальныеКлючиПоУмолчанию()
    {
        var files = new InMemoryConfigFiles().Add("loghub.config", "sink=file");

        var settings = new LogHubSettings(Load(files));

        Assert.AreEqual("file", settings.Sink);
        Assert.AreEqual("plain", settings.Format);
    }

    [TestMethod]
    public void LoadInto_ПрофильConsole_ПрименяетНастройкиПрофиля()
    {
        var files = new InMemoryConfigFiles()
            .Add("loghub.config", "profile=console")
            .Add("profiles/console.config", "sink=console", "format=plain");

        var settings = new LogHubSettings(Load(files));

        Assert.AreEqual("console", settings.Sink);
        Assert.AreEqual("plain", settings.Format);
    }

    [TestMethod]
    public void LoadInto_ПрофильFile_МеняетПриёмникИФормат()
    {
        var files = new InMemoryConfigFiles()
            .Add("loghub.config", "profile=file")
            .Add("profiles/file.config", "sink=file", "format=json", "minSeverity=Warning");

        var settings = new LogHubSettings(Load(files));

        Assert.AreEqual("file", settings.Sink);
        Assert.AreEqual("json", settings.Format);
        Assert.AreEqual("Warning", settings.MinSeverity);
    }

    [TestMethod]
    public void LoadInto_СменаСтрокиProfile_МеняетПоведениеБезИзмененияКода()
    {
        var profiles = new InMemoryConfigFiles()
            .Add("profiles/console.config", "sink=console")
            .Add("profiles/file.config", "sink=file");

        var first = new LogHubSettings(Load(profiles.Add("loghub.config", "profile=console")));
        var second = new LogHubSettings(Load(profiles.Add("loghub.config", "profile=file")));

        Assert.AreEqual("console", first.Sink);
        Assert.AreEqual("file", second.Sink);
    }

    [TestMethod]
    public void LoadInto_ЯвныйКлючОсновногоФайла_СильнееПрофиля()
    {
        var files = new InMemoryConfigFiles()
            .Add("loghub.config", "profile=file", "format=csv")
            .Add("profiles/file.config", "sink=file", "format=json");

        var settings = new LogHubSettings(Load(files));

        Assert.AreEqual("csv", settings.Format);
        Assert.AreEqual("file", settings.Sink);
    }

    [TestMethod]
    public void LoadInto_ПрофильВПодпапке_ИщетсяРядомСОсновнымФайлом()
    {
        var files = new InMemoryConfigFiles()
            .Add("cfg/loghub.config", "profile=file")
            .Add("cfg/profiles/file.config", "sink=file");

        var settings = new LogHubSettings(Load(files, "cfg/loghub.config"));

        Assert.AreEqual("file", settings.Sink);
    }

    [TestMethod]
    public void LoadInto_ПрофильНеНайден_БросаетFileNotFoundExceptionСИменемПрофиля()
    {
        var files = new InMemoryConfigFiles().Add("loghub.config", "profile=nope");

        var ex = Check.Throws<FileNotFoundException>(() => Load(files));

        StringAssert.Contains(ex.Message, "nope");
    }
}
