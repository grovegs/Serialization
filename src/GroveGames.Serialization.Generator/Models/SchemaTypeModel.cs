namespace GroveGames.Serialization.Generator.Models;

internal sealed record SchemaTypeModel
{
    private readonly string _namespace;
    private readonly string _name;
    private readonly string _fullName;
    private readonly bool _isValueType;
    private readonly EquatableArray<SchemaMemberModel> _members;
    private readonly EquatableArray<DiagnosticInfo> _diagnostics;
    private readonly LocationInfo? _location;
    private readonly EquatableArray<RegisteredMemberModel> _registeredMembers;

    public string Namespace => _namespace;
    public string Name => _name;
    public string FullName => _fullName;
    public bool IsValueType => _isValueType;
    public EquatableArray<SchemaMemberModel> Members => _members;
    public EquatableArray<DiagnosticInfo> Diagnostics => _diagnostics;
    public LocationInfo? Location => _location;
    public EquatableArray<RegisteredMemberModel> RegisteredMembers => _registeredMembers;
    public string FormatterName => Name + "Formatter";
    public string FormatterFullName => string.IsNullOrEmpty(Namespace) ? "global::" + FormatterName : "global::" + Namespace + "." + FormatterName;

    public bool IsValid
    {
        get
        {
            foreach (var diagnostic in Diagnostics)
            {
                if (SchemaDiagnostics.Find(diagnostic.Id).DefaultSeverity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)
                {
                    return false;
                }
            }

            return true;
        }
    }

    public SchemaTypeModel(string @namespace, string name, string fullName, bool isValueType, EquatableArray<SchemaMemberModel> members, EquatableArray<DiagnosticInfo> diagnostics, LocationInfo? location, EquatableArray<RegisteredMemberModel> registeredMembers)
    {
        _namespace = @namespace;
        _name = name;
        _fullName = fullName;
        _isValueType = isValueType;
        _members = members;
        _diagnostics = diagnostics;
        _location = location;
        _registeredMembers = registeredMembers;
    }
}
