using LogHub.Configuration;

namespace LogHub.Tests.Fakes;

/// <summary>Быстрая сборка чистого IConfigService для теста (каждый раз новый экземпляр).</summary>
public static class TestConfig
{
    public static ConfigService Create(params (string Key, string Value)[] pairs)
    {
        var config = new ConfigService();
        foreach (var (key, value) in pairs)
        {
            config.SetValue(key, value);
        }

        return config;
    }

    public static ConfigService Standard(string sink, string format = "plain", string minSeverity = "Info")
    {
        return Create(
            ("sink", sink),
            ("format", format),
            ("minSeverity", minSeverity),
            ("connection", "local"),
            ("source", "text"));
    }
}
