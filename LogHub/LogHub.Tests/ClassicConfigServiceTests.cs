using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using LogHub.Configuration.Singletons;
using LogHub.Tests.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>
/// Классический синглтон. Экземпляр один на весь тестовый прогон, состояние переносится между тестами,
/// а сбросить его штатными средствами нельзя: конструктор приватный.
/// </summary>
[TestClass]
public class ClassicConfigServiceTests
{
    [TestMethod]
    public void Instance_ВозвращаетОдинИТотЖеЭкземпляр()
    {
        Assert.AreSame(ClassicConfigService.Instance(), ClassicConfigService.Instance());
    }

    [TestMethod]
    public void Instance_ПараллельныйДоступ_ВсегдаОдинЭкземпляр()
    {
        var seen = new ConcurrentBag<ClassicConfigService>();

        Parallel.For(0, 200, _ => seen.Add(ClassicConfigService.Instance()));

        var distinct = new HashSet<ClassicConfigService>(seen);
        Assert.AreEqual(1, distinct.Count);
    }

    [TestMethod]
    public void SetValue_ЗатемGetValue_УникальныйКлюч_ВозвращаетЗначение()
    {
        var target = ClassicConfigService.Instance();
        var key = Guid.NewGuid().ToString();   // уникальный ключ — чтобы не зависеть от других тестов

        target.SetValue(key, "value");

        Assert.AreEqual("value", target.GetValue(key));
    }

    [TestMethod]
    public void GetValue_НесуществующийКлюч_БросаетKeyNotFoundException()
    {
        Check.Throws<KeyNotFoundException>(() => ClassicConfigService.Instance().GetValue(Guid.NewGuid().ToString()));
    }

    /// <summary>
    /// ДЕМОНСТРАЦИЯ ПРОБЛЕМЫ, часть 1 из 2. Каждый из двух тестов (этот и следующий) проходит в одиночку:
    /// ключ ещё не записан. В одном наборе тот, что выполнится вторым, упадёт: первый уже записал ключ
    /// в тот же единственный экземпляр. Какой именно упадёт, зависит от порядка выполнения — это и есть
    /// «лотерея». Тесты отключены, иначе CI красный; чтобы увидеть падение, временно уберите оба [Ignore].
    /// </summary>
    [TestMethod]
    [Ignore("Демонстрация проблемы: состояние синглтона переносится между тестами, результат зависит от порядка. См. docs отчёта ЛР5")]
    public void СостояниеПереноситсяМеждуТестами_Часть1()
    {
        var target = ClassicConfigService.Instance();

        Check.Throws<KeyNotFoundException>(() => target.GetValue("перенесённый-ключ"));
        target.SetValue("перенесённый-ключ", "записан тестом");
    }

    /// <summary>ДЕМОНСТРАЦИЯ ПРОБЛЕМЫ, часть 2 из 2: зеркальный тест, см. часть 1.</summary>
    [TestMethod]
    [Ignore("Демонстрация проблемы: состояние синглтона переносится между тестами, результат зависит от порядка. См. docs отчёта ЛР5")]
    public void СостояниеПереноситсяМеждуТестами_Часть2()
    {
        var target = ClassicConfigService.Instance();

        Check.Throws<KeyNotFoundException>(() => target.GetValue("перенесённый-ключ"));
        target.SetValue("перенесённый-ключ", "записан тестом");
    }
}
