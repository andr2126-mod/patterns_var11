using System.Collections.Generic;
using System.IO;

namespace LogHub.Sources;

/// <summary>Читает строки из файла на диске (лениво, построчно).</summary>
public sealed class FileLogSource : ILogSource
{
    private readonly LogInput _input;

    public FileLogSource(LogInput input)
    {
        _input = input;
    }

    public IEnumerable<string> ReadLines()
    {
        return File.ReadLines(_input.Path);
    }
}
