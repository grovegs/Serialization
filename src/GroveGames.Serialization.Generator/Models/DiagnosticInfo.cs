using Microsoft.CodeAnalysis;

namespace GroveGames.Serialization.Generator.Models;

internal sealed record DiagnosticInfo
{
    private readonly string _id;
    private readonly LocationInfo? _location;
    private readonly EquatableArray<string> _arguments;

    public string Id => _id;
    public LocationInfo? Location => _location;
    public EquatableArray<string> Arguments => _arguments;

    public DiagnosticInfo(string id, LocationInfo? location, EquatableArray<string> arguments)
    {
        _id = id;
        _location = location;
        _arguments = arguments;
    }

    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location? location, params string[] arguments)
    {
        return new DiagnosticInfo(descriptor.Id, LocationInfo.From(location), new EquatableArray<string>(arguments));
    }

    public Diagnostic ToDiagnostic()
    {
        var arguments = new object[Arguments.Count];

        for (var i = 0; i < Arguments.Count; i++)
        {
            arguments[i] = Arguments[i];
        }

        return Diagnostic.Create(SchemaDiagnostics.Find(Id), Location?.ToLocation(), arguments);
    }
}
