using LogHub.Configuration;

namespace LogHub.Sinks;

/// <summary>Регистрируется автоматически (TypeDiscovery) под именем «memory» — править реестр не нужно.</summary>
public sealed class InMemorySinkFactory : ILogSinkFactory
{
    public string Name => "memory";

    public ILogSink Create(LogHubSettings settings)
    {
        return new InMemorySink();
    }
}
