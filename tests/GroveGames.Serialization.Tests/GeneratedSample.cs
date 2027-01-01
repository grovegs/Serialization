namespace GroveGames.Serialization.Tests;

[Schema]
public sealed class GeneratedSample
{
    public bool Flag;
    public short Small;
    public byte Tiny;
    public int Count;
    public uint Unsigned;
    public long Large;
    public float Ratio;
    public double Precise;
    public string? Title;
    public GeneratedRarity Rarity;
    public int? Optional;
    public int? Missing;
    public GeneratedPoint Position;
    public GeneratedPoint? MaybePosition;
    public GeneratedChild? Child;
    public List<GeneratedChild>? Children;
    public double[]? Scores;
    public List<int[]>? Grid;
    public Dictionary<string, int>? Stats;
    public DataValue Extra;

    public string? Property { get; set; }

    [Ignore]
    public int Ignored;
}
