namespace GroveGames.Serialization.Tests;

[Schema]
public sealed class BuiltinSample
{
    public Guid Id;
    public DateTime Created;
    public DateTime Unspecified;
    public DateTimeOffset At;
    public TimeSpan Duration;
    public TimeSpan Negative;
    public Guid? MaybeId;
    public Guid? OtherId;
    public List<DateTime>? Dates;
}
