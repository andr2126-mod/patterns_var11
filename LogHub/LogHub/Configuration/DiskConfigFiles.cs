using System.Collections.Generic;
using System.IO;

namespace LogHub.Configuration;

/// <summary>Настоящие файлы на диске.</summary>
public sealed class DiskConfigFiles : IConfigFiles
{
    public bool Exists(string path)
    {
        return File.Exists(path);
    }

    public IEnumerable<string> ReadLines(string path)
    {
        return File.ReadAllLines(path);
    }
}
