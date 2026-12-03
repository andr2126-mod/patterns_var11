using System;
using System.Collections.Generic;
using System.Linq;

namespace LogHub.Graphs;

/// <summary>
/// Граф зависимостей сервисов: узел — сервис, ребро «зависит от».
/// Два обхода (в глубину и в ширину), каждый в двух реализациях итератора:
/// через yield return (DepthFirst, BreadthFirst) и вручную (DepthFirstManual, BreadthFirstManual).
/// Обход корня null даёт пустую последовательность. Циклы не зацикливают обход; сам цикл находит FindCycle.
/// </summary>
public sealed class DependencyGraph
{
    private readonly Dictionary<string, Node> _byName = new(StringComparer.Ordinal);
    private readonly List<Node> _nodes = new();

    public IReadOnlyList<Node> Nodes => _nodes;

    public Node GetOrAdd(string name)
    {
        if (!_byName.TryGetValue(name, out var node))
        {
            node = new Node(name);
            _byName.Add(name, node);
            _nodes.Add(node);
        }

        return node;
    }

    public Node Find(string name)
    {
        return _byName.GetValueOrDefault(name);
    }

    public void AddDependency(string from, string to)
    {
        var source = GetOrAdd(from);
        var target = GetOrAdd(to);

        if (!source.Dependencies.Contains(target))
        {
            source.AddDependency(target);
        }
    }

    // ----- итераторы на yield return (компилятор строит конечный автомат сам) -----

    public IEnumerable<Node> DepthFirst(Node root)
    {
        return Own(root) == null ? Array.Empty<Node>() : DepthFirstCore(root);
    }

    public IEnumerable<Node> BreadthFirst(Node root)
    {
        return Own(root) == null ? Array.Empty<Node>() : BreadthFirstCore(root);
    }

    // ----- ручные итераторы: тот же результат, состояние в явных полях -----

    public IEnumerable<Node> DepthFirstManual(Node root)
    {
        return Own(root) == null ? Array.Empty<Node>() : new NodeSequence(() => new DepthFirstEnumerator(root));
    }

    public IEnumerable<Node> BreadthFirstManual(Node root)
    {
        return Own(root) == null ? Array.Empty<Node>() : new NodeSequence(() => new BreadthFirstEnumerator(root));
    }

    // Проверка: узел должен принадлежать этому графу (null допустим — пустой обход).
    private Node Own(Node root)
    {
        if (root != null && !_nodes.Contains(root))
        {
            throw new ArgumentException("Узел не принадлежит этому графу", nameof(root));
        }

        return root;
    }

    /// <summary>Первый найденный цикл в виде пути «A, B, C, A» или пустой список, если циклов нет.</summary>
    public IReadOnlyList<Node> FindCycle()
    {
        var state = new Dictionary<Node, bool>();   // false — узел в текущем пути, true — полностью обработан
        var path = new List<Node>();

        foreach (var node in _nodes)
        {
            var cycle = Visit(node, state, path);
            if (cycle != null)
            {
                return cycle;
            }
        }

        return Array.Empty<Node>();
    }

    public static string FormatPath(IEnumerable<Node> path)
    {
        return string.Join(" → ", path.Select(node => node.Name));
    }

    private static IEnumerable<Node> DepthFirstCore(Node root)
    {
        var visited = new HashSet<Node>();
        var stack = new Stack<Node>();
        stack.Push(root);

        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (!visited.Add(node))
            {
                continue;
            }

            yield return node;

            for (var i = node.Dependencies.Count - 1; i >= 0; i--)
            {
                if (!visited.Contains(node.Dependencies[i]))
                {
                    stack.Push(node.Dependencies[i]);
                }
            }
        }
    }

    private static IEnumerable<Node> BreadthFirstCore(Node root)
    {
        var visited = new HashSet<Node> { root };
        var queue = new Queue<Node>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            yield return node;

            foreach (var dependency in node.Dependencies)
            {
                if (visited.Add(dependency))
                {
                    queue.Enqueue(dependency);
                }
            }
        }
    }

    private static List<Node> Visit(Node node, Dictionary<Node, bool> state, List<Node> path)
    {
        if (state.TryGetValue(node, out var done))
        {
            if (done)
            {
                return null;
            }

            // Узел уже в текущем пути: нашли цикл, отрезаем его от начала повторения.
            var start = path.IndexOf(node);
            var cycle = path.GetRange(start, path.Count - start);
            cycle.Add(node);
            return cycle;
        }

        state[node] = false;
        path.Add(node);

        foreach (var dependency in node.Dependencies)
        {
            var cycle = Visit(dependency, state, path);
            if (cycle != null)
            {
                return cycle;
            }
        }

        path.RemoveAt(path.Count - 1);
        state[node] = true;
        return null;
    }
}
