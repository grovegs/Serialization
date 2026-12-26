namespace GroveGames.Serialization.Tests;

[Schema]
public sealed class BuiltinRow
{
    public Guid Id;
    public DateTime Expires;
    public TimeSpan Cooldown;
}
