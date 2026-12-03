using System.Collections.Generic;
using LogHub.Configuration;
using LogHub.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>
/// Обычный класс + контейнер. Здесь нет и не может быть теста, зависящего от порядка выполнения:
/// каждый тест создаёт свой экземпляр (или свой провайдер), общего состояния нет.
/// </summary>
[TestClass]
public class ConfigServiceContainerTests
{
    // Те же два «зеркальных» теста, что в ЛР-демонстрации для синглтонов, — но здесь оба обычные и проходят
    // в любом порядке и в любом наборе.
    [TestMethod]
    public void СостояниеНеПереноситсяМеждуТестами_Часть1()
    {
        var target = new ConfigService();

        Check.Throws<KeyNotFoundException>(() => target.GetValue("перенесённый-ключ"));
        target.SetValue("перенесённый-ключ", "записан тестом");
    }

    [TestMethod]
    public void СостояниеНеПереноситсяМеждуТестами_Часть2()
    {
        var target = new ConfigService();

        Check.Throws<KeyNotFoundException>(() => target.GetValue("перенесённый-ключ"));
        target.SetValue("перенесённый-ключ", "записан тестом");
    }

    [TestMethod]
    public void SetValue_ЗатемGetValue_ВозвращаетЗначение()
    {
        var target = new ConfigService();

        target.SetValue("k", "v");

        Assert.AreEqual("v", target.GetValue("k"));
    }

    [TestMethod]
    public void GetValue_НесуществующийКлюч_БросаетKeyNotFoundException()
    {
        Check.Throws<KeyNotFoundException>(() => new ConfigService().GetValue("нет"));
    }

    [TestMethod]
    public void AddSingleton_ДваЗапросаВОдномПровайдере_ОдинЭкземпляр()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfigService, ConfigService>();
        using var provider = services.BuildServiceProvider();

        Assert.AreSame(provider.GetRequiredService<IConfigService>(), provider.GetRequiredService<IConfigService>());
    }

    [TestMethod]
    public void AddSingleton_ДваПровайдера_СостояниеНезависимо()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfigService, ConfigService>();
        using var first = services.BuildServiceProvider();
        using var second = services.BuildServiceProvider();

        first.GetRequiredService<IConfigService>().SetValue("k", "v");

        Check.Throws<KeyNotFoundException>(() => second.GetRequiredService<IConfigService>().GetValue("k"));
    }

    [TestMethod]
    public void AddTransient_КаждыйЗапрос_НовыйЭкземпляр()
    {
        var services = new ServiceCollection();
        services.AddTransient<IConfigService, ConfigService>();
        using var provider = services.BuildServiceProvider();

        Assert.AreNotSame(provider.GetRequiredService<IConfigService>(), provider.GetRequiredService<IConfigService>());
    }

    [TestMethod]
    public void Потребитель_ПолучаетПодменённуюРеализациюБезСбросаСтатики()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfigService>(new FixedConfig("file"));
        services.AddSingleton<LogHubSettings>();
        using var provider = services.BuildServiceProvider();

        Assert.AreEqual("file", provider.GetRequiredService<LogHubSettings>().Sink);
    }

    private sealed class FixedConfig : IConfigService
    {
        private readonly string _value;

        public FixedConfig(string value)
        {
            _value = value;
        }

        public string GetValue(string key)
        {
            return _value;
        }

        public void SetValue(string key, string value)
        {
            // Подмена только для чтения: запись не нужна.
        }
    }
}
