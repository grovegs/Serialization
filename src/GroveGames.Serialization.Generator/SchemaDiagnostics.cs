using Microsoft.CodeAnalysis;

namespace GroveGames.Serialization.Generator;

internal static class SchemaDiagnostics
{
    private const string Category = "GroveGames.Serialization";

    public static readonly DiagnosticDescriptor UnsupportedType = new(
        "GGS001", "Unsupported schema type", "'{0}' cannot be a schema type because nested and generic types are not supported", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor DuplicateFieldName = new(
        "GGS002", "Duplicate field name", "Members of '{0}' map to the same field name '{1}'", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor UnsupportedMember = new(
        "GGS003", "Unsupported member", "'{0}' cannot be serialized: {1}", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor RegisteredMember = new(
        "GGS004", "Member needs a formatter", "'{0}' has type '{1}', which has no [Schema] and no [Formatter] in this assembly, so saving it fails unless another assembly registers a formatter for it", Category, DiagnosticSeverity.Warning, true);

    public static readonly DiagnosticDescriptor MissingConstructor = new(
        "GGS006", "Missing constructor", "'{0}' needs a parameterless constructor, or a constructor whose parameters match its members by name and type, to be deserialized", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor InvalidFormatter = new(
        "GGS008", "Invalid formatter", "Formatter '{0}' must be a public or internal, non-abstract, non-generic class or struct that implements IFormatter<T> once and has a parameterless constructor", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor DuplicateFormatter = new(
        "GGS012", "Duplicate formatter", "'{0}' has more than one formatter in this assembly, so registration would fail at startup", Category, DiagnosticSeverity.Error, true);

    public static readonly DiagnosticDescriptor MemberNotSaved = new(
        "GGS013", "Member is not saved", "'{0}' is not saved: {1}", Category, DiagnosticSeverity.Warning, true);

    public static DiagnosticDescriptor Find(string id)
    {
        return id switch
        {
            "GGS001" => UnsupportedType,
            "GGS002" => DuplicateFieldName,
            "GGS003" => UnsupportedMember,
            "GGS004" => RegisteredMember,
            "GGS006" => MissingConstructor,
            "GGS012" => DuplicateFormatter,
            "GGS013" => MemberNotSaved,
            _ => InvalidFormatter
        };
    }
}
