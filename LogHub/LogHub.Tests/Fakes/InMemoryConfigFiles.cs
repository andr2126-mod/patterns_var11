using System.Collections.Generic;
using LogHub.Configuration;

namespace LogHub.Tests.Fakes;

/// <summary>Файлы конфигурации в памяти: путь -> строки. Разделители пути нормализуются, чтобы тесты шли и на Windows.</summary>
public sealed class InMemoryConfigFiles : IConfigFiles
{
    private readonly Dictionary<string, string[]> _files = new();

    public InMemoryConfigFiles Add(string path, params string[] lines)
    {
        _files[Normalize(path)] = lines;
        return this;
    }

    public bool Exists(string path)
    {
        return _files.ContainsKey(Normalize(path));
    }

    public IEnumerable<string> ReadLines(string path)
    {
        return _files[Normalize(path)];
    }

    private static string Normalize(string path)
    {
        return path.Replace('\\', '/');
    }
}
