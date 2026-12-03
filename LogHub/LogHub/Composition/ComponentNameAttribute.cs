using System;

namespace LogHub.Composition;

/// <summary>
/// Имя компонента в конфигурации (значение ключей sink, format, source).
/// Новый приёмник или формат = новый класс с этим атрибутом: контейнер находит его сам,
/// существующие файлы не правятся (принцип OCP из ЛР 4).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class ComponentNameAttribute : Attribute
{
    public ComponentNameAttribute(string name)
    {
        Name = name;
    }

    public string Name { get; }
}
