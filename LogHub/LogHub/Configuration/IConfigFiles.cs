using System.Collections.Generic;

namespace LogHub.Configuration;

/// <summary>Доступ к файлам конфигурации. Тесты подставляют файлы в памяти и не трогают диск.</summary>
public interface IConfigFiles
{
    bool Exists(string path);

    IEnumerable<string> ReadLines(string path);
}
