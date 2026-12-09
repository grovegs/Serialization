using GroveGames.Serialization.Generator.Models;
using Microsoft.CodeAnalysis;

namespace GroveGames.Serialization.Generator;

internal static class SchemaTypeParser
{
    private const string IgnoreAttribute = "GroveGames.Serialization.IgnoreAttribute";

    public static SchemaTypeModel Parse(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var type = (INamedTypeSymbol)context.TargetSymbol;
        var compilation = context.SemanticModel.Compilation;
        var location = type.Locations.FirstOrDefault();
        var diagnostics = new List<DiagnosticInfo>();
        var members = new List<SchemaMemberModel>();
        var registered = new List<RegisteredMemberModel>();
        var ns = type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString();
        var fullName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        if (type.ContainingType != null || type.IsGenericType)
        {
            diagnostics.Add(DiagnosticInfo.Create(SchemaDiagnostics.UnsupportedType, location, type.ToDisplayString()));
            return Model(ns, type, fullName, members, diagnostics, registered);
        }

        ReportInheritedMembers(type, location, diagnostics);

        var candidates = new List<Candidate>();

        foreach (var member in type.GetMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (member.IsStatic || member.IsImplicitlyDeclared || member.DeclaredAccessibility != Accessibility.Public || IsIgnored(member))
            {
                continue;
            }

            if (member is IFieldSymbol field)
            {
                if (!field.IsConst)
                {
                    candidates.Add(new Candidate(member, field.Type, field.IsReadOnly ? MemberAccess.Constructor : MemberAccess.Assignment));
                }
            }
            else if (member is IPropertySymbol property)
            {
                if (property.IsIndexer || property.GetMethod == null || property.GetMethod.DeclaredAccessibility != Accessibility.Public)
                {
                    continue;
                }

                var access = MemberAccess.Constructor;

                if (property.SetMethod != null && property.SetMethod.DeclaredAccessibility == Accessibility.Public)
                {
                    access = property.SetMethod.IsInitOnly ? MemberAccess.Initializer : MemberAccess.Assignment;
                }

                candidates.Add(new Candidate(member, property.Type, access));
            }
        }

        var constructor = FindConstructor(type, candidates);

        if (type.IsAbstract || (constructor == null && !type.IsValueType && !HasParameterlessConstructor(type)))
        {
            diagnostics.Add(DiagnosticInfo.Create(SchemaDiagnostics.MissingConstructor, location, type.ToDisplayString()));
        }

        foreach (var candidate in candidates)
        {
            var member = candidate.Member;
            var parameterIndex = constructor == null ? -1 : ParameterIndex(constructor, candidate);

            if (candidate.Access == MemberAccess.Constructor && parameterIndex < 0)
            {
                diagnostics.Add(DiagnosticInfo.Create(SchemaDiagnostics.MemberNotSaved, member.Locations.FirstOrDefault(), member.ToDisplayString(), $"it cannot be set when reading; give '{type.Name}' a constructor whose parameters match its members by name and type, make it settable or mark it [Ignore]"));
                continue;
            }

            var shape = TypeShapes.Create(candidate.Type, compilation, out var error);

            if (shape == null)
            {
                diagnostics.Add(DiagnosticInfo.Create(SchemaDiagnostics.UnsupportedMember, member.Locations.FirstOrDefault(), member.ToDisplayString(), error ?? "unsupported type"));
                continue;
            }

            AddRegisteredTypes(member, candidate.Type, registered);

            var fieldName = FieldNames.ToCamelCase(member.Name);

            foreach (var existing in members)
            {
                if (existing.FieldName == fieldName)
                {
                    diagnostics.Add(DiagnosticInfo.Create(SchemaDiagnostics.DuplicateFieldName, member.Locations.FirstOrDefault(), type.ToDisplayString(), fieldName));
                }
            }

            members.Add(new SchemaMemberModel(member.Name, fieldName, shape, parameterIndex, candidate.Access == MemberAccess.Initializer));
        }

        return Model(ns, type, fullName, members, diagnostics, registered);
    }

    private static SchemaTypeModel Model(string ns, INamedTypeSymbol type, string fullName, List<SchemaMemberModel> members, List<DiagnosticInfo> diagnostics, List<RegisteredMemberModel> registered)
    {
        return new SchemaTypeModel(ns, type.Name, fullName, type.IsValueType, new EquatableArray<SchemaMemberModel>([.. members]), new EquatableArray<DiagnosticInfo>([.. diagnostics]), LocationInfo.From(type.Locations.FirstOrDefault()), new EquatableArray<RegisteredMemberModel>([.. registered]));
    }

    private static void ReportInheritedMembers(INamedTypeSymbol type, Location? location, List<DiagnosticInfo> diagnostics)
    {
        for (var baseType = type.BaseType; baseType != null && baseType.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType); baseType = baseType.BaseType)
        {
            foreach (var member in baseType.GetMembers())
            {
                if (!member.IsStatic && !member.IsImplicitlyDeclared && member.DeclaredAccessibility == Accessibility.Public && member is IFieldSymbol or IPropertySymbol { IsIndexer: false } && !IsIgnored(member) && type.GetMembers(member.Name).IsEmpty)
                {
                    diagnostics.Add(DiagnosticInfo.Create(SchemaDiagnostics.MemberNotSaved, location, member.ToDisplayString(), $"members inherited from '{baseType.ToDisplayString()}' are not serialized; declare them on '{type.Name}'"));
                    return;
                }
            }
        }
    }

    // Types from packages that register their own formatters, and other assemblies' schema types, need no formatter here.
    private static void AddRegisteredTypes(ISymbol member, ITypeSymbol type, List<RegisteredMemberModel> registered)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                AddRegisteredTypes(member, array.ElementType, registered);
                return;
            case INamedTypeSymbol named when named.IsGenericType:
                foreach (var argument in named.TypeArguments)
                {
                    AddRegisteredTypes(member, argument, registered);
                }

                return;
            case INamedTypeSymbol named when named.SpecialType == SpecialType.None && named.TypeKind is TypeKind.Class or TypeKind.Struct && !TypeShapes.HasSchema(named) && !IsKnownFormatterNamespace(named):
                registered.Add(new RegisteredMemberModel(member.ToDisplayString(), named.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), LocationInfo.From(member.Locations.FirstOrDefault())));
                return;
        }
    }

    private static bool IsKnownFormatterNamespace(INamedTypeSymbol type)
    {
        var ns = type.ContainingNamespace.ToDisplayString();

        if (ns == "System")
        {
            return type.Name is "DateTime" or "DateTimeOffset" or "TimeSpan" or "Guid";
        }

        return ns.StartsWith("UnityEngine", StringComparison.Ordinal) || ns.StartsWith("Unity.Mathematics", StringComparison.Ordinal) || ns.StartsWith("GroveGames.", StringComparison.Ordinal);
    }

    private static IMethodSymbol? FindConstructor(INamedTypeSymbol type, List<Candidate> candidates)
    {
        IMethodSymbol? best = null;

        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.Length == 0 || constructor.IsImplicitlyDeclared || constructor.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
            {
                continue;
            }

            if (best != null && best.Parameters.Length >= constructor.Parameters.Length)
            {
                continue;
            }

            if (MatchesMembers(constructor, candidates))
            {
                best = constructor;
            }
        }

        return best;
    }

    private static bool MatchesMembers(IMethodSymbol constructor, List<Candidate> candidates)
    {
        var setsConstructorMember = false;

        foreach (var parameter in constructor.Parameters)
        {
            var matched = false;

            foreach (var candidate in candidates)
            {
                if (parameter.RefKind == RefKind.None && Matches(parameter, candidate))
                {
                    matched = true;
                    setsConstructorMember |= candidate.Access == MemberAccess.Constructor;
                    break;
                }
            }

            if (!matched)
            {
                return false;
            }
        }

        return setsConstructorMember;
    }

    private static int ParameterIndex(IMethodSymbol constructor, Candidate candidate)
    {
        for (var i = 0; i < constructor.Parameters.Length; i++)
        {
            if (Matches(constructor.Parameters[i], candidate))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool Matches(IParameterSymbol parameter, Candidate candidate)
    {
        return string.Equals(parameter.Name, candidate.Member.Name, StringComparison.OrdinalIgnoreCase) && SymbolEqualityComparer.Default.Equals(parameter.Type, candidate.Type);
    }

    private static bool HasParameterlessConstructor(INamedTypeSymbol type)
    {
        foreach (var constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.Length == 0 && constructor.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsIgnored(ISymbol member)
    {
        foreach (var attribute in member.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == IgnoreAttribute)
            {
                return true;
            }
        }

        return false;
    }

    private enum MemberAccess
    {
        Assignment,
        Initializer,
        Constructor
    }

    private readonly struct Candidate
    {
        public readonly ISymbol Member;
        public readonly ITypeSymbol Type;
        public readonly MemberAccess Access;

        public Candidate(ISymbol member, ITypeSymbol type, MemberAccess access)
        {
            Member = member;
            Type = type;
            Access = access;
        }
    }
}
