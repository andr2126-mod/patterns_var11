using System.IO;

namespace LogHub.Importing;

/// <summary>Открывает текстовый файл для чтения. Тесты подставляют StringReader и не трогают диск.</summary>
public interface ITextFileOpener
{
    TextReader Open(string path);
}
