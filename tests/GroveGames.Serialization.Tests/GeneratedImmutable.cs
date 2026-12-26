namespace GroveGames.Serialization.Tests;

[Schema]
public sealed class GeneratedImmutable
{
    public readonly string? Name;
    public readonly GeneratedImmutablePoint[]? Points;
    public string? Note;

    public GeneratedImmutable(string? name, GeneratedImmutablePoint[]? points, int level)
    {
        Name = name;
        Points = points;
        Level = level;
        Note = "initial";
    }

    public int Level { get; }

    public GeneratedRarity Rarity { get; init; }
}
