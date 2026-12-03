namespace LogHub.Configuration;

/// <summary>
/// Типизированный доступ к настройкам LogHub поверх IConfigService.
/// Значения по умолчанию подставляет ConfigLoader, поэтому здесь только чтение ключей.
/// </summary>
public sealed class LogHubSettings
{
    private readonly IConfigService _config;

    public LogHubSettings(IConfigService config)
    {
        _config = config;
    }

    public string Sink => _config.GetValue("sink");

    public string MinSeverity => _config.GetValue("minSeverity");

    public string Format => _config.GetValue("format");

    public string Connection => _config.GetValue("connection");

    public string Source => _config.GetValue("source");
}
