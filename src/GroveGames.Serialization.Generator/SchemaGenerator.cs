using System.Collections.Immutable;
using GroveGames.Serialization.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GroveGames.Serialization.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class SchemaGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var schemas = context.SyntaxProvider.ForAttributeWithMetadataName(
            "GroveGames.Serialization.SchemaAttribute",
            static (node, _) => node is TypeDeclarationSyntax,
            static (context, cancellationToken) => SchemaTypeParser.Parse(context, cancellationToken));

        context.RegisterSourceOutput(schemas, static (context, model) =>
        {
            foreach (var diagnostic in model.Diagnostics)
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            if (model.IsValid)
            {
                context.AddSource(HintName(model), FormatterEmitter.Emit(model));
            }
        });

        var formatters = context.SyntaxProvider.ForAttributeWithMetadataName(
                "GroveGames.Serialization.FormatterAttribute",
                static (node, _) => node is TypeDeclarationSyntax,
                static (context, cancellationToken) => FormatterParser.Parse(context, cancellationToken))
            .Where(static model => model != null);

        context.RegisterSourceOutput(formatters, static (context, model) =>
        {
            foreach (var diagnostic in model!.Diagnostics)
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }
        });

        var registration = schemas.Collect()
            .Combine(formatters.Collect())
            .Combine(context.CompilationProvider.Select(static (compilation, _) => CreateTarget(compilation)));

        context.RegisterSourceOutput(registration, static (context, data) => Register(context, data.Left.Left, data.Left.Right!, data.Right));
    }

    private static TargetModel CreateTarget(Compilation compilation)
    {
        var alwaysLinkAssembly = compilation.GetTypeByMetadataName("UnityEngine.Scripting.AlwaysLinkAssemblyAttribute");
        var isAlwaysLinked = false;

        if (alwaysLinkAssembly != null)
        {
            foreach (var attribute in compilation.Assembly.GetAttributes())
            {
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, alwaysLinkAssembly))
                {
                    isAlwaysLinked = true;
                    break;
                }
            }
        }

        return new TargetModel(
            compilation.AssemblyName ?? "Assembly",
            compilation.GetTypeByMetadataName("UnityEngine.RuntimeInitializeOnLoadMethodAttribute") != null,
            compilation.GetTypeByMetadataName("UnityEditor.InitializeOnLoadMethodAttribute") != null,
            compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.ModuleInitializerAttribute") != null,
            alwaysLinkAssembly != null && !isAlwaysLinked,
            compilation.GetTypeByMetadataName("UnityEngine.Scripting.PreserveAttribute") != null);
    }

    private static void Register(SourceProductionContext context, ImmutableArray<SchemaTypeModel> schemas, ImmutableArray<FormatterModel?> formatters, TargetModel target)
    {
        var validSchemas = new List<SchemaTypeModel>();
        var registered = new HashSet<string>();

        foreach (var schema in schemas)
        {
            if (schema.IsValid)
            {
                validSchemas.Add(schema);
                registered.Add(schema.FullName);
            }
        }

        var validFormatters = new List<FormatterModel>();
        var hasConflict = false;
        var targets = new HashSet<string>(registered);

        foreach (var formatter in formatters)
        {
            if (formatter is { IsValid: true })
            {
                targets.Add(formatter.TargetFullName);
            }
        }

        var claimed = new HashSet<string>();

        foreach (var formatter in formatters)
        {
            if (formatter is not { IsValid: true })
            {
                continue;
            }

            // A second formatter for one type, including the list formatter generated for every schema and formatter, fails the whole registration.
            if (registered.Contains(formatter.TargetFullName) || !claimed.Add(formatter.TargetFullName) || IsGeneratedList(formatter.TargetFullName, targets))
            {
                context.ReportDiagnostic(Diagnostic.Create(SchemaDiagnostics.DuplicateFormatter, null, formatter.TargetFullName.Replace("global::", string.Empty)));
                hasConflict = true;
                continue;
            }

            validFormatters.Add(formatter);
        }

        foreach (var formatter in validFormatters)
        {
            registered.Add(formatter.TargetFullName);
        }

        ReportMissingFormatters(context, validSchemas, registered);

        if (hasConflict)
        {
            return;
        }

        if (validSchemas.Count == 0 && validFormatters.Count == 0)
        {
            return;
        }

        validSchemas.Sort(static (left, right) => string.CompareOrdinal(left.FullName, right.FullName));
        validFormatters.Sort(static (left, right) => string.CompareOrdinal(left.FullName, right.FullName));
        context.AddSource("FormatterRegistration.g.cs", RegistrationEmitter.Emit(target, validSchemas, validFormatters));
    }

    private static bool IsGeneratedList(string target, HashSet<string> targets)
    {
        const string ListPrefix = "global::System.Collections.Generic.List<";
        return target.StartsWith(ListPrefix, StringComparison.Ordinal) && target.EndsWith(">", StringComparison.Ordinal) && targets.Contains(target.Substring(ListPrefix.Length, target.Length - ListPrefix.Length - 1));
    }

    private static void ReportMissingFormatters(SourceProductionContext context, List<SchemaTypeModel> schemas, HashSet<string> registered)
    {
        foreach (var schema in schemas)
        {
            foreach (var member in schema.RegisteredMembers)
            {
                if (!registered.Contains(member.TypeName))
                {
                    context.ReportDiagnostic(Diagnostic.Create(SchemaDiagnostics.RegisteredMember, member.Location?.ToLocation(), member.MemberName, member.TypeName.Replace("global::", string.Empty)));
                }
            }
        }
    }

    private static string HintName(SchemaTypeModel model)
    {
        return model.FullName.Replace("global::", string.Empty).Replace('<', '_').Replace('>', '_') + "Formatter.g.cs";
    }
}
