using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace LogHub.Graphs;

/// <summary>
/// Строит граф зависимостей по регистрациям контейнера: ребро «A -> B», если выбранный контейнером
/// конструктор реализации A принимает B (или IEnumerable&lt;B&gt;). Регистрации-лямбды зависимостей не раскрывают.
/// </summary>
public static class ServiceGraphBuilder
{
    public static DependencyGraph Build(IServiceCollection services)
    {
        var graph = new DependencyGraph();
        var registered = new HashSet<Type>(services.Select(d => d.ServiceType));

        foreach (var descriptor in services)
        {
            var from = descriptor.ServiceType.Name;
            graph.GetOrAdd(from);

            var implementation = descriptor.ImplementationType;
            if (implementation == null)
            {
                continue;
            }

            // Как у контейнера: из конструкторов, все параметры которых известны, берётся самый длинный.
            var constructor = implementation.GetConstructors()
                .Where(c => c.GetParameters().All(p => registered.Contains(Unwrap(p.ParameterType))))
                .OrderByDescending(c => c.GetParameters().Length)
                .FirstOrDefault();

            if (constructor == null)
            {
                continue;
            }

            foreach (var parameter in constructor.GetParameters())
            {
                graph.AddDependency(from, Unwrap(parameter.ParameterType).Name);
            }
        }

        return graph;
    }

    private static Type Unwrap(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? type.GetGenericArguments()[0]
            : type;
    }
}
