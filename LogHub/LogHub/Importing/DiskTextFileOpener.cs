using System.IO;

namespace LogHub.Importing;

/// <summary>Настоящий файл на диске.</summary>
public sealed class DiskTextFileOpener : ITextFileOpener
{
    public TextReader Open(string path)
    {
        return new StreamReader(path);
    }
}
