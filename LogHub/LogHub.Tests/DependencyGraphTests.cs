using System.Collections.Generic;
using System.Linq;
using LogHub.Composition;
using LogHub.Graphs;
using LogHub.Sources;
using LogHub.Tests.Fakes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LogHub.Tests;

/// <summary>Итератор: два обхода графа, вложенные foreach, циклы, две реализации итератора.</summary>
[TestClass]
public class DependencyGraphTests
{
    // Эталонный граф:   A -> B, C;  B -> D;  C -> D, E;  D -> F;  E -> F
    private static DependencyGraph Reference()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("A", "B");
        graph.AddDependency("A", "C");
        graph.AddDependency("B", "D");
        graph.AddDependency("C", "D");
        graph.AddDependency("C", "E");
        graph.AddDependency("D", "F");
        graph.AddDependency("E", "F");
        return graph;
    }

    private static DependencyGraph Cyclic()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("A", "B");
        graph.AddDependency("B", "C");
        graph.AddDependency("C", "A");
        return graph;
    }

    private static string Names(IEnumerable<Node> nodes)
    {
        return string.Join(",", nodes.Select(n => n.Name));
    }

    [TestMethod]
    public void DepthFirst_ЭталонныйГраф_ПорядокВГлубину()
    {
        var graph = Reference();

        Assert.AreEqual("A,B,D,F,C,E", Names(graph.DepthFirst(graph.Find("A"))));
    }

    [TestMethod]
    public void BreadthFirst_ЭталонныйГраф_ПорядокВШирину()
    {
        var graph = Reference();

        Assert.AreEqual("A,B,C,D,E,F", Names(graph.BreadthFirst(graph.Find("A"))));
    }

    [TestMethod]
    public void ВложенныеForeach_ДваОбходаПоОдномуГрафуНеМешаютДругДругу()
    {
        var graph = Reference();
        var pairs = new List<string>();

        foreach (var service in graph.DepthFirst(graph.Find("A")))
        {
            foreach (var dependency in graph.BreadthFirst(service))
            {
                pairs.Add($"{service.Name}>{dependency.Name}");
            }
        }

        Assert.AreEqual(
            "A>A,A>B,A>C,A>D,A>E,A>F,B>B,B>D,B>F,D>D,D>F,F>F,C>C,C>D,C>E,C>F,E>E,E>F",
            string.Join(",", pairs));
    }

    [TestMethod]
    public void ВложенныеForeach_РучныеИтераторы_ДаютТотЖеРезультат()
    {
        var graph = Reference();
        var pairs = new List<string>();

        foreach (var service in graph.DepthFirstManual(graph.Find("A")))
        {
            foreach (var dependency in graph.BreadthFirstManual(service))
            {
                pairs.Add($"{service.Name}>{dependency.Name}");
            }
        }

        Assert.AreEqual(18, pairs.Count);
        Assert.AreEqual("A>A", pairs[0]);
        Assert.AreEqual("E>F", pairs[^1]);
    }

    [TestMethod]
    public void ГрафСЦиклом_ОбходКонечен()
    {
        var graph = Cyclic();

        Assert.AreEqual("A,B,C", Names(graph.DepthFirst(graph.Find("A"))));
        Assert.AreEqual("A,B,C", Names(graph.BreadthFirst(graph.Find("A"))));
        Assert.AreEqual("A,B,C", Names(graph.DepthFirstManual(graph.Find("A"))));
        Assert.AreEqual("A,B,C", Names(graph.BreadthFirstManual(graph.Find("A"))));
    }

    [TestMethod]
    public void FindCycle_ГрафСЦиклом_ВозвращаетПутьСПовторомНачала()
    {
        var cycle = Cyclic().FindCycle();

        Assert.AreEqual("A → B → C → A", DependencyGraph.FormatPath(cycle));
    }

    [TestMethod]
    public void FindCycle_ЦиклНеСНачальногоУзла_ПутьНачинаетсяСУзлаЦикла()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("X", "A");
        graph.AddDependency("A", "B");
        graph.AddDependency("B", "A");

        Assert.AreEqual("A → B → A", DependencyGraph.FormatPath(graph.FindCycle()));
    }

    [TestMethod]
    public void FindCycle_ПетляНаСебя_ЭтоЦикл()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("A", "A");

        Assert.AreEqual("A → A", DependencyGraph.FormatPath(graph.FindCycle()));
    }

    [TestMethod]
    public void FindCycle_ГрафБезЦиклов_ПустойСписок()
    {
        Assert.AreEqual(0, Reference().FindCycle().Count);
    }

    [TestMethod]
    public void ПустойГраф_ОбходыИПоискЦиклаПусты()
    {
        var graph = new DependencyGraph();

        Assert.AreEqual(0, graph.Nodes.Count);
        Assert.AreEqual(0, graph.DepthFirst(null).Count());
        Assert.AreEqual(0, graph.BreadthFirst(null).Count());
        Assert.AreEqual(0, graph.DepthFirstManual(null).Count());
        Assert.AreEqual(0, graph.FindCycle().Count);
    }

    [TestMethod]
    public void ГрафИзОднойВершины_ОбходыВозвращаютТолькоЕё()
    {
        var graph = new DependencyGraph();
        var only = graph.GetOrAdd("Единственный");

        Assert.AreEqual("Единственный", Names(graph.DepthFirst(only)));
        Assert.AreEqual("Единственный", Names(graph.BreadthFirst(only)));
        Assert.AreEqual("Единственный", Names(graph.DepthFirstManual(only)));
        Assert.AreEqual("Единственный", Names(graph.BreadthFirstManual(only)));
    }

    [TestMethod]
    public void ОбеРеализацииИтератора_ДаютОдинаковуюПоследовательность()
    {
        foreach (var graph in new[] { Reference(), Cyclic() })
        {
            var root = graph.Nodes[0];

            Assert.AreEqual(Names(graph.DepthFirst(root)), Names(graph.DepthFirstManual(root)));
            Assert.AreEqual(Names(graph.BreadthFirst(root)), Names(graph.BreadthFirstManual(root)));
        }
    }

    [TestMethod]
    public void РучнойПеречислитель_ResetНачинаетОбходЗаново()
    {
        var graph = Reference();
        using var enumerator = graph.DepthFirstManual(graph.Find("A")).GetEnumerator();

        enumerator.MoveNext();
        enumerator.MoveNext();
        enumerator.Reset();
        enumerator.MoveNext();

        Assert.AreEqual("A", enumerator.Current.Name);
    }

    [TestMethod]
    public void РучнойПеречислитель_ПослеКонцаCurrentПустойИMoveNextFalse()
    {
        var graph = new DependencyGraph();
        using var enumerator = graph.DepthFirstManual(graph.GetOrAdd("A")).GetEnumerator();

        Assert.IsTrue(enumerator.MoveNext());
        Assert.IsFalse(enumerator.MoveNext());
        Assert.IsNull(enumerator.Current);
    }

    [TestMethod]
    public void ДваПеречислителяОдногоОбхода_ИдутНезависимо()
    {
        var graph = Reference();
        var sequence = graph.BreadthFirstManual(graph.Find("A"));
        using var first = sequence.GetEnumerator();
        using var second = sequence.GetEnumerator();

        first.MoveNext();
        first.MoveNext();
        second.MoveNext();

        Assert.AreEqual("B", first.Current.Name);
        Assert.AreEqual("A", second.Current.Name);
    }

    [TestMethod]
    public void Обход_УзелЧужогоГрафа_БросаетArgumentException()
    {
        var foreign = new DependencyGraph().GetOrAdd("Чужой");

        Check.Throws<System.ArgumentException>(() => Reference().DepthFirst(foreign));
    }

    [TestMethod]
    public void AddDependency_ПовторноеРебро_НеДублируется()
    {
        var graph = new DependencyGraph();
        graph.AddDependency("A", "B");
        graph.AddDependency("A", "B");

        Assert.AreEqual(1, graph.Find("A").Dependencies.Count);
    }

    // ----- граф реальных сервисов LogHub -----

    [TestMethod]
    public void ServiceGraphBuilder_СтроитЗависимостиПроцессораИзРегистрацийКонтейнера()
    {
        var services = new ServiceCollection();
        services.AddLogHub(TestConfig.Standard("memory"), new LogInput("x"), typeof(DependencyGraph).Assembly);

        var graph = ServiceGraphBuilder.Build(services);
        var root = graph.Find("LogProcessor");

        Assert.AreEqual("ILogImporter,ILogFilter,ILogFormatter,ILogSink", Names(root.Dependencies));
        Assert.AreEqual(0, graph.FindCycle().Count);
        Assert.IsTrue(Names(graph.DepthFirst(root)).Contains("LogHubSettings"));
    }
}
