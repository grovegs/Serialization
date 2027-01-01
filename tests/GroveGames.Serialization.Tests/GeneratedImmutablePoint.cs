namespace GroveGames.Serialization.Tests;

[Schema]
public readonly struct GeneratedImmutablePoint
{
    public readonly int X;
    public readonly int Y;

    public GeneratedImmutablePoint(int x, int y)
    {
        X = x;
        Y = y;
    }
}
