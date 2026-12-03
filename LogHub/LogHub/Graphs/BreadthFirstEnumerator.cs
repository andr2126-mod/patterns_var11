using System.Collections;
using System.Collections.Generic;

namespace LogHub.Graphs;

/// <summary>Обход в ширину, написанный вручную (очередь вместо стека). Остальное — как у DepthFirstEnumerator.</summary>
public sealed class BreadthFirstEnumerator : IEnumerator<Node>
{
    private readonly Node _root;
    private readonly Queue<Node> _queue = new();
    private readonly HashSet<Node> _visited = new();

    public BreadthFirstEnumerator(Node root)
    {
        _root = root;
        Reset();
    }

    public Node Current { get; private set; }

    object IEnumerator.Current => Current;

    public bool MoveNext()
    {
        if (_queue.Count == 0)
        {
            Current = null;
            return false;
        }

        var node = _queue.Dequeue();
        foreach (var dependency in node.Dependencies)
        {
            // Узел помечается посещённым при постановке в очередь: так он не попадёт в неё дважды.
            if (_visited.Add(dependency))
            {
                _queue.Enqueue(dependency);
            }
        }

        Current = node;
        return true;
    }

    public void Reset()
    {
        _queue.Clear();
        _visited.Clear();
        Current = null;
        _visited.Add(_root);
        _queue.Enqueue(_root);
    }

    public void Dispose()
    {
        _queue.Clear();
        _visited.Clear();
        Current = null;
    }
}
