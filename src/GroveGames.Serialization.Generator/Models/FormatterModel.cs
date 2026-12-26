namespace GroveGames.Serialization.Generator.Models;

internal sealed record FormatterModel
{
    private readonly string _fullName;
    private readonly string _targetFullName;
    private readonly EquatableArray<DiagnosticInfo> _diagnostics;

    public string FullName => _fullName;
    public string TargetFullName => _targetFullName;
    public EquatableArray<DiagnosticInfo> Diagnostics => _diagnostics;
    public bool IsValid => Diagnostics.Count == 0;

    public FormatterModel(string fullName, string targetFullName, EquatableArray<DiagnosticInfo> diagnostics)
    {
        _fullName = fullName;
        _targetFullName = targetFullName;
        _diagnostics = diagnostics;
    }
}
