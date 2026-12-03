using System.Collections.Concurrent;

namespace LogHub.Configuration;

/// <summary>
/// Обычный класс: публичный конструктор, время жизни (один на приложение, новый на запрос и т.д.)
/// задаёт контейнер внедрения зависимостей. Именно эта реализация используется в LogHub.
/// Состояние принадлежит экземпляру, поэтому в тесте можно создать чистый экземпляр.
/// </summary>
public sealed class ConfigService : IConfigService
{
    private readonly ConcurrentDictionary<string, string> _values = new();

    public string GetValue(string key)
    {
        return _values[key];
    }

    public void SetValue(string key, string value)
    {
        _values[key] = value;
    }
}
