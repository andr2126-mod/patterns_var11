using System.Collections.Generic;

namespace LogHub.Graphs;

/// <summary>Узел графа зависимостей: сервис и список сервисов, от которых он зависит.</summary>
public sealed class Node
{
    private readonly List<Node> _dependencies = new();

    public Node(string name)
    {
        Name = name;
    }

    public string Name { get; }

    public IReadOnlyList<Node> Dependencies => _dependencies;

    internal void AddDependency(Node dependency)
    {
        _dependencies.Add(dependency);
    }

    public override string ToString()
    {
        return Name;
    }
}
