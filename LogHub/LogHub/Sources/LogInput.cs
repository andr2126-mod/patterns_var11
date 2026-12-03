namespace LogHub.Sources;

/// <summary>Параметры запуска, нужные источнику: путь к входному файлу логов. Регистрируется в контейнере как значение.</summary>
public sealed record LogInput(string Path);
