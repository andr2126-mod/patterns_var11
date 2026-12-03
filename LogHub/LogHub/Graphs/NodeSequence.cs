using System;
using System.Collections;
using System.Collections.Generic;

namespace LogHub.Graphs;

/// <summary>
/// Коллекция обхода: при каждом GetEnumerator() выдаёт НОВЫЙ перечислитель, поэтому вложенные foreach
/// по одному и тому же графу работают независимо. Коллекция и перечислитель — разные объекты
/// (в отличие от антипримера, где коллекция сама реализует IEnumerator).
/// </summary>
public sealed class NodeSequence : IEnumerable<Node>
{
    private readonly Func<IEnumerator<Node>> _create;

    public NodeSequence(Func<IEnumerator<Node>> create)
    {
        _create = create;
    }

    public IEnumerator<Node> GetEnumerator()
    {
        return _create();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
