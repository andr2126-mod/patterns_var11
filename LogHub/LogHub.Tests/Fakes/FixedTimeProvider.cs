using System;

namespace LogHub.Tests.Fakes;

/// <summary>Часы, которые показывают заданное время: тесты не зависят от настоящего «сейчас».</summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now)
    {
        _now = now;
    }

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }
}
