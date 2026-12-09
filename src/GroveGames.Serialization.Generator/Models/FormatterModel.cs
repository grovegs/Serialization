namespace GroveGames.Serialization.Generator.Models;

internal sealed record FormatterModel(string FullName, string TargetFullName, EquatableArray<DiagnosticInfo> Diagnostics)
{
    public bool IsValid => Diagnostics.Count == 0;
}
