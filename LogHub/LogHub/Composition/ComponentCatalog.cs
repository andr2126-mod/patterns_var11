using System;
using System.Collections.Generic;
using System.Reflection;

namespace LogHub.Composition;

/// <summary>
/// Ищет в сборке реализации контракта по имени из атрибута ComponentName.
/// Только находит тип: создаёт объект контейнер, со всеми зависимостями через конструктор.
/// </summary>
public static class ComponentCatalog
{
    /// <summary>Тип с указанным именем или null, если такого нет. Два типа с одним именем — ошибка.</summary>
    public static Type Find(Assembly assembly, Type contract, string name)
    {
        Type found = null;

        foreach (var type in Candidates(assembly, contract))
        {
            if (!string.Equals(NameOf(type), name, StringComparison.Ordinal))
            {
                continue;
            }

            if (found != null)
            {
                throw new InvalidOperationException(
                    $"Имя '{name}' носят два типа: {found.Name} и {type.Name}");
            }

            found = type;
        }

        return found;
    }

    public static IReadOnlyCollection<string> Names(Assembly assembly, Type contract)
    {
        var names = new List<string>();
        foreach (var type in Candidates(assembly, contract))
        {
            names.Add(NameOf(type));
        }

        return names;
    }

    private static IEnumerable<Type> Candidates(Assembly assembly, Type contract)
    {
        foreach (var type in assembly.GetTypes())
        {
            if (type.IsClass && !type.IsAbstract && contract.IsAssignableFrom(type) && NameOf(type) != null)
            {
                yield return type;
            }
        }
    }

    private static string NameOf(Type type)
    {
        return type.GetCustomAttribute<ComponentNameAttribute>(inherit: false)?.Name;
    }
}
