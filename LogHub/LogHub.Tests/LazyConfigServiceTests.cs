using System;
using System.Collections.Generic;
using LogHub.Configuration.Singletons;
using LogHub.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Синглтон на Lazy&lt;T&gt;: потокобезопасность проще, а проблема для тестов та же.</summary>
[TestClass]
public class LazyConfigServiceTests
{
    [TestMethod]
    public void Instance_ВозвращаетОдинИТотЖеЭкземпляр()
    {
        Assert.AreSame(LazyConfigService.Instance(), LazyConfigService.Instance());
    }

    [TestMethod]
    public void SetValue_ЗатемGetValue_УникальныйКлюч_ВозвращаетЗначение()
    {
        var target = LazyConfigService.Instance();
        var key = Guid.NewGuid().ToString();

        target.SetValue(key, "value");

        Assert.AreEqual("value", target.GetValue(key));
    }

    [TestMethod]
    public void GetValue_НесуществующийКлюч_БросаетKeyNotFoundException()
    {
        Check.Throws<KeyNotFoundException>(() => LazyConfigService.Instance().GetValue(Guid.NewGuid().ToString()));
    }

    /// <summary>ДЕМОНСТРАЦИЯ ПРОБЛЕМЫ, часть 1 из 2 (см. ClassicConfigServiceTests): тот же эффект на Lazy.</summary>
    [TestMethod]
    [Ignore("Демонстрация проблемы: Lazy-синглтон тоже хранит состояние на весь процесс, результат зависит от порядка. См. docs отчёта ЛР5")]
    public void СостояниеПереноситсяМеждуТестами_Часть1()
    {
        var target = LazyConfigService.Instance();

        Check.Throws<KeyNotFoundException>(() => target.GetValue("перенесённый-ключ-lazy"));
        target.SetValue("перенесённый-ключ-lazy", "записан тестом");
    }

    /// <summary>ДЕМОНСТРАЦИЯ ПРОБЛЕМЫ, часть 2 из 2.</summary>
    [TestMethod]
    [Ignore("Демонстрация проблемы: Lazy-синглтон тоже хранит состояние на весь процесс, результат зависит от порядка. См. docs отчёта ЛР5")]
    public void СостояниеПереноситсяМеждуТестами_Часть2()
    {
        var target = LazyConfigService.Instance();

        Check.Throws<KeyNotFoundException>(() => target.GetValue("перенесённый-ключ-lazy"));
        target.SetValue("перенесённый-ключ-lazy", "записан тестом");
    }
}
