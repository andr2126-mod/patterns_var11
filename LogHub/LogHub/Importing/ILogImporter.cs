namespace LogHub.Importing;

/// <summary>
/// Стратегия импорта: откуда и в каком формате брать записи. LogProcessor получает конкретную
/// реализацию через конструктор и ничего не знает ни об источнике, ни о формате.
/// Выбор реализации — настройкой «source», без if и switch.
/// </summary>
public interface ILogImporter
{
    ImportResult Import();
}
