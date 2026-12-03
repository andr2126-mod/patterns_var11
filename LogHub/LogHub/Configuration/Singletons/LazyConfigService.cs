using System;
using System.Collections.Concurrent;

namespace LogHub.Configuration.Singletons;

/// <summary>
/// Синглтон через Lazy&lt;T&gt;: потокобезопасность и ленивость даёт сама Lazy, ручная блокировка не нужна.
/// Проблема для тестов та же, что у классического: единственный экземпляр на процесс и глобальная точка доступа.
/// Нужен только для демонстрации в ЛР 5 и в LogHub не используется.
/// </summary>
public sealed class LazyConfigService : IConfigService
{
    private static readonly Lazy<LazyConfigService> Holder = new(() => new LazyConfigService());

    private readonly ConcurrentDictionary<string, string> _values = new();

    private LazyConfigService()
    {
    }

    public static LazyConfigService Instance()
    {
        return Holder.Value;
    }

    public string GetValue(string key)
    {
        return _values[key];
    }

    public void SetValue(string key, string value)
    {
        _values[key] = value;
    }
}
