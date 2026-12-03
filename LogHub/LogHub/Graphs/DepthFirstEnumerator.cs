using System.Collections;
using System.Collections.Generic;

namespace LogHub.Graphs;

/// <summary>
/// Обход в глубину, написанный вручную: MoveNext, Current, Reset, Dispose, состояние — в полях.
/// Ровно то, что компилятор генерирует сам для yield return (см. DependencyGraph.DepthFirst).
/// Порядок: сначала сам узел, затем его зависимости в порядке добавления; посещённые узлы пропускаются,
/// поэтому цикл в графе не приводит к бесконечному обходу.
/// </summary>
public sealed class DepthFirstEnumerator : IEnumerator<Node>
{
    private readonly Node _root;
    private readonly Stack<Node> _stack = new();
    private readonly HashSet<Node> _visited = new();

    public DepthFirstEnumerator(Node root)
    {
        _root = root;
        Reset();
    }

    public Node Current { get; private set; }

    object IEnumerator.Current => Current;

    public bool MoveNext()
    {
        while (_stack.Count > 0)
        {
            var node = _stack.Pop();
            if (!_visited.Add(node))
            {
                continue;
            }

            for (var i = node.Dependencies.Count - 1; i >= 0; i--)
            {
                if (!_visited.Contains(node.Dependencies[i]))
                {
                    _stack.Push(node.Dependencies[i]);
                }
            }

            Current = node;
            return true;
        }

        Current = null;
        return false;
    }

    public void Reset()
    {
        _stack.Clear();
        _visited.Clear();
        Current = null;
        _stack.Push(_root);
    }

    public void Dispose()
    {
        _stack.Clear();
        _visited.Clear();
        Current = null;
    }
}
