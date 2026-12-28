using Microsoft.Extensions.Time.Testing;

namespace KapsulMektup.Tests.Support;

public static class TestClock
{
    public static readonly DateTimeOffset Start = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

    public static FakeTimeProvider Create() => new(Start);
}
