using System.Collections.Generic;
using System.IO;

namespace LogHub.Configuration;

/// <summary>
/// Заполняет IConfigService: значения по умолчанию -> профиль -> явные ключи основного файла.
/// Профиль выбирается ключом «profile» в основном файле (например, profile=file) и лежит рядом:
/// profiles/&lt;имя&gt;.config. Смена профиля = правка одной строки, без перекомпиляции.
/// Причина изменения — правила слоения конфигурации.
/// </summary>
public sealed class ConfigLoader
{
    private const string ProfileKey = "profile";

    private static readonly KeyValuePair<string, string>[] Defaults =
    {
        new("sink", "console"),
        new("minSeverity", "Info"),
        new("format", "plain"),
        new("connection", "local"),
        new("source", "text"),
    };

    private readonly IConfigFiles _files;
    private readonly string _path;

    public ConfigLoader(IConfigFiles files, string path)
    {
        _files = files;
        _path = path;
    }

    public void LoadInto(IConfigService config)
    {
        foreach (var pair in Defaults)
        {
            config.SetValue(pair.Key, pair.Value);
        }

        if (!_files.Exists(_path))
        {
            return;
        }

        var main = ConfigParser.Parse(_files.ReadLines(_path));

        if (main.TryGetValue(ProfileKey, out var profile))
        {
            var directory = Path.GetDirectoryName(_path) ?? string.Empty;
            var profilePath = Path.Combine(directory, "profiles", profile + ".config");

            if (!_files.Exists(profilePath))
            {
                throw new FileNotFoundException($"Профиль '{profile}' не найден: {profilePath}", profilePath);
            }

            Apply(config, ConfigParser.Parse(_files.ReadLines(profilePath)));
            config.SetValue(ProfileKey, profile);
        }

        // Явные ключи основного файла сильнее профиля.
        main.Remove(ProfileKey);
        Apply(config, main);
    }

    private static void Apply(IConfigService config, Dictionary<string, string> values)
    {
        foreach (var pair in values)
        {
            config.SetValue(pair.Key, pair.Value);
        }
    }
}
