namespace LogHub.Configuration;

/// <summary>
/// Хранилище настроек «ключ — значение». Общий интерфейс для трёх реализаций из ЛР 5:
/// классического синглтона, синглтона на Lazy&lt;T&gt; и обычного класса, время жизни которого задаёт контейнер.
/// </summary>
public interface IConfigService
{
    /// <summary>Значение по ключу. Если ключа нет — KeyNotFoundException.</summary>
    string GetValue(string key);

    void SetValue(string key, string value);
}
