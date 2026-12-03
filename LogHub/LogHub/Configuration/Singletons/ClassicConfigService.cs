using System.Collections.Concurrent;

namespace LogHub.Configuration.Singletons;

/// <summary>
/// Классический синглтон: приватный конструктор, статический Instance(), двойная проверка с блокировкой.
/// Нужен только для демонстрации в ЛР 5 и НЕ используется в LogHub (в контейнер не регистрируется).
/// Проблема для тестов: состояние живёт в статическом поле на весь процесс, сбросить его нельзя.
/// </summary>
public sealed class ClassicConfigService : IConfigService
{
    // volatile обязателен: без него другой поток может увидеть ссылку на объект
    // до того, как конструктор завершил инициализацию полей.
    private static volatile ClassicConfigService _instance;
    private static readonly object Sync = new();

    private readonly ConcurrentDictionary<string, string> _values = new();

    private ClassicConfigService()
    {
    }

    public static ClassicConfigService Instance()
    {
        if (_instance == null)
        {
            lock (Sync)
            {
                if (_instance == null)
                {
                    _instance = new ClassicConfigService();
                }
            }
        }

        return _instance;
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
