using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GroveGames.Serialization.Generator.Tests;

public sealed class SchemaGeneratorTests
{
    [Fact]
    public void Generate_ValidSchema_EmitsFormatterAndRegistrationThatCompile()
    {
        var result = Run("""
            using System.Collections.Generic;
            using GroveGames.Serialization;

            namespace Game;

            [Schema]
            public sealed class Save
            {
                public string Name;
                public List<Item> Items;
                public Dictionary<string, int> Stats;
                public int? Optional;
            }

            [Schema]
            public struct Item
            {
                public int Id;
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.Contains(result.GeneratedSources, source => source.Contains("internal sealed class SaveFormatter"));
        Assert.Contains(result.GeneratedSources, source =>
            source.Contains("internal static class TestsFormatterRegistration")
            && source.Contains("[global::System.Runtime.CompilerServices.ModuleInitializer]")
            && source.Contains("registrar.AddFormatter(global::Game.SaveFormatter.Instance);"));
    }

    [Fact]
    public void Generate_UnityCompilation_RegistersAtUnityStartup()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace UnityEngine
            {
                public enum RuntimeInitializeLoadType { SubsystemRegistration }

                public sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute
                {
                    public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType)
                    {
                    }
                }
            }

            namespace UnityEditor
            {
                public sealed class InitializeOnLoadMethodAttribute : System.Attribute
                {
                }
            }

            namespace Game
            {
                [Schema]
                public sealed class Save
                {
                    public int Level;
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.Contains(result.GeneratedSources, source =>
            source.Contains("[global::UnityEngine.RuntimeInitializeOnLoadMethod(global::UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]")
            && source.Contains("[global::UnityEditor.InitializeOnLoadMethod]")
            && !source.Contains("ModuleInitializer"));
    }

    [Fact]
    public void Generate_UnityCompilation_KeepsRegistrationThroughStripping()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace UnityEngine
            {
                public enum RuntimeInitializeLoadType { SubsystemRegistration }

                public sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute
                {
                    public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType)
                    {
                    }
                }
            }

            namespace UnityEngine.Scripting
            {
                [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = false)]
                public sealed class AlwaysLinkAssemblyAttribute : System.Attribute
                {
                }

                public sealed class PreserveAttribute : System.Attribute
                {
                }
            }

            namespace Game
            {
                [Schema]
                public sealed class Save
                {
                    public int Level;
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.Contains(result.GeneratedSources, source =>
            source.Contains("[assembly: global::UnityEngine.Scripting.AlwaysLinkAssembly]")
            && source.Contains("[global::UnityEngine.Scripting.Preserve]"));
    }

    [Fact]
    public void Generate_AssemblyAlreadyAlwaysLinked_DoesNotRepeatAttribute()
    {
        var result = Run("""
            using GroveGames.Serialization;

            [assembly: UnityEngine.Scripting.AlwaysLinkAssembly]

            namespace UnityEngine
            {
                public enum RuntimeInitializeLoadType { SubsystemRegistration }

                public sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute
                {
                    public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType)
                    {
                    }
                }
            }

            namespace UnityEngine.Scripting
            {
                [System.AttributeUsage(System.AttributeTargets.Assembly, AllowMultiple = false)]
                public sealed class AlwaysLinkAssemblyAttribute : System.Attribute
                {
                }

                public sealed class PreserveAttribute : System.Attribute
                {
                }
            }

            namespace Game
            {
                [Schema]
                public sealed class Save
                {
                    public int Level;
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.DoesNotContain(result.GeneratedSources, source => source.Contains("AlwaysLinkAssembly"));
    }

    [Fact]
    public void Generate_MarkedFormatter_IsRegisteredWithList()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace Game;

            public struct Point
            {
                public int X;
            }

            [Formatter]
            internal sealed class PointFormatter : IFormatter<Point>
            {
                public void Write<TWriter>(ref TWriter writer, Point value) where TWriter : struct, IFormatWriter
                {
                    writer.WriteInt32(value.X);
                }

                public Point Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader
                {
                    return new Point { X = reader.ReadInt32() };
                }

                public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer)
                    where TReader : struct, IFormatReader
                    where TWriter : struct, IFormatWriter
                {
                    writer.WriteInt32(reader.ReadInt32());
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.Contains(result.GeneratedSources, source =>
            source.Contains("registrar.AddFormatter(new global::Game.PointFormatter());")
            && source.Contains("new global::GroveGames.Serialization.ListFormatter<global::Game.Point>()"));
    }

    [Theory]
    [InlineData("public sealed class Outer { [Schema] public sealed class Inner { } }", "GGS001")]
    [InlineData("[Schema] public sealed class Box<T> { }", "GGS001")]
    [InlineData("[Schema] public sealed class Twin { public int Name; public int name; }", "GGS002")]
    [InlineData("[Schema] public sealed class Big { public ulong Value; }", "GGS003")]
    [InlineData("[Schema] public sealed class Grid { public int[,] Cells; }", "GGS003")]
    [InlineData("[Schema] public sealed class Keyed { public System.Collections.Generic.Dictionary<int, int> Map; }", "GGS003")]
    [InlineData("[Schema] public sealed class Located { public System.Uri Address; }", "GGS004")]
    [InlineData("[Schema] public sealed class NoDefault { public NoDefault(int value) { } }", "GGS006")]
    [InlineData("[Schema] public sealed class WrongType { public readonly int Value; public WrongType(long value) { } }", "GGS006")]
    [InlineData("[Schema] public sealed class Hidden { public readonly int Value; private Hidden(int value) { Value = value; } }", "GGS006")]
    [InlineData("[Schema] public abstract class Shape { public readonly int Sides; public Shape(int sides) { Sides = sides; } }", "GGS006")]
    [InlineData("[Formatter] public sealed class NotAFormatter { }", "GGS008")]
    [InlineData("public sealed class Outer { [Formatter] private sealed class Hidden : IFormatter<int> { public void Write<TWriter>(ref TWriter writer, int value) where TWriter : struct, IFormatWriter { } public int Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader => 0; public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer) where TReader : struct, IFormatReader where TWriter : struct, IFormatWriter { } } }", "GGS008")]
    [InlineData("[Schema] public sealed class Pair { } [Formatter] public sealed class PairFormatter2 : IFormatter<Pair> { public void Write<TWriter>(ref TWriter writer, Pair value) where TWriter : struct, IFormatWriter { } public Pair Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader => null; public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer) where TReader : struct, IFormatReader where TWriter : struct, IFormatWriter { } }", "GGS012")]
    [InlineData("[Schema] public sealed class Locked { public readonly int Value; }", "GGS013")]
    [InlineData("[Schema] public sealed class Partial { public readonly int Kept; public readonly int Lost; public Partial() { } public Partial(int kept) { Kept = kept; } }", "GGS013")]
    [InlineData("[Schema] public sealed class Bag { public System.Collections.Generic.List<int> Items { get; } = new(); }", "GGS013")]
    [InlineData("public class BaseRecord { public int Shared; } [Schema] public sealed class Child : BaseRecord { public int Own; }", "GGS013")]
    public void Generate_InvalidSchema_ReportsDiagnostic(string declarations, string id)
    {
        var result = Run("using GroveGames.Serialization;\nnamespace Game;\n" + declarations);

        Assert.Contains(result.GeneratorDiagnostics, diagnostic => diagnostic.Id == id);
    }

    [Fact]
    public void Generate_BuiltinMembers_NeedNoFormatter()
    {
        var result = Run("""
            using System;
            using System.Collections.Generic;
            using GroveGames.Serialization;

            namespace Game;

            [Schema]
            public sealed class Session
            {
                public Guid Id;
                public DateTime Start;
                public DateTimeOffset At;
                public TimeSpan Length;
                public Guid? Parent;
                public List<DateTime> Dates;
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void Generate_ImmutableSchemas_ReadThroughConstructorAndInitializer()
    {
        var result = Run("""
            using System.Collections.Generic;
            using GroveGames.Serialization;

            namespace System.Runtime.CompilerServices
            {
                internal static class IsExternalInit
                {
                }
            }

            namespace Game
            {
                [Schema]
                public readonly struct Reward
                {
                    public readonly string Id;
                    public readonly int Amount;

                    public Reward(int amount, string id)
                    {
                        Id = id;
                        Amount = amount;
                    }
                }

                [Schema]
                public sealed class Offer
                {
                    public readonly string Name;
                    public List<Reward> Rewards;

                    public Offer(string name)
                    {
                        Name = name;
                    }

                    public int Price { get; }

                    public int @class { get; init; }

                    public Offer(string name, int price)
                    {
                        Name = name;
                        Price = price;
                    }
                }

                [Schema]
                public sealed class Settings
                {
                    public string Language { get; init; }
                    public int Volume;
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.Contains(result.GeneratedSources, source => source.Contains("var value = new global::Game.Reward(member1, member0);"));
        Assert.Contains(result.GeneratedSources, source => source.Contains("var value = new global::Game.Offer(member0, member2) { @class = member3 };"));
        Assert.Contains(result.GeneratedSources, source => source.Contains("var value = new global::Game.Settings() { Language = member0 };"));
    }

    [Fact]
    public void Generate_ConstructorThatSetsNoReadonlyMember_KeepsParameterlessConstruction()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace Game;

            [Schema]
            public sealed class Counter
            {
                public int Count;

                public Counter()
                {
                }

                public Counter(int count)
                {
                    Count = count;
                }
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
        Assert.Contains(result.GeneratedSources, source => source.Contains("var value = new global::Game.Counter();"));
    }

    [Fact]
    public void Generate_KeywordMemberName_Compiles()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace Game;

            [Schema]
            public sealed class Calendar
            {
                public int @event;
                public string @class;
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void Generate_MemberTypeWithFormatterInAssembly_ReportsNoMissingFormatter()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace Game;

            public sealed class Coin { }

            [Formatter]
            public sealed class CoinFormatter : IFormatter<Coin>
            {
                public void Write<TWriter>(ref TWriter writer, Coin value) where TWriter : struct, IFormatWriter { }
                public Coin Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader => null;
                public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer) where TReader : struct, IFormatReader where TWriter : struct, IFormatWriter { }
            }

            [Schema]
            public sealed class Purse
            {
                public Coin Coin;
            }
            """);

        Assert.DoesNotContain(result.GeneratorDiagnostics, diagnostic => diagnostic.Id == "GGS004");
    }

    [Fact]
    public void Generate_JaggedArrayMember_Compiles()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace Game;

            [Schema]
            public sealed class Grid
            {
                public int[][] Cells;
                public string[] Names;
            }
            """);

        Assert.Empty(result.GeneratorDiagnostics);
        Assert.Empty(result.CompilationErrors);
    }

    [Fact]
    public void Generate_ListFormatterDeclaredBeforeItsItemFormatter_ReportsDuplicateFormatter()
    {
        var result = Run("""
            using System.Collections.Generic;
            using GroveGames.Serialization;

            namespace Game;

            public sealed class Coin { }

            [Formatter]
            public sealed class ACoinsFormatter : IFormatter<List<Coin>>
            {
                public void Write<TWriter>(ref TWriter writer, List<Coin> value) where TWriter : struct, IFormatWriter { }
                public List<Coin> Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader => null;
                public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer) where TReader : struct, IFormatReader where TWriter : struct, IFormatWriter { }
            }

            [Formatter]
            public sealed class ZCoinFormatter : IFormatter<Coin>
            {
                public void Write<TWriter>(ref TWriter writer, Coin value) where TWriter : struct, IFormatWriter { }
                public Coin Read<TReader>(ref TReader reader) where TReader : struct, IFormatReader => null;
                public void Transcode<TReader, TWriter>(ref TReader reader, ref TWriter writer) where TReader : struct, IFormatReader where TWriter : struct, IFormatWriter { }
            }
            """);

        Assert.Contains(result.GeneratorDiagnostics, diagnostic => diagnostic.Id == "GGS012");
    }

    [Fact]
    public void Generate_IgnoredInheritedMember_ReportsNothing()
    {
        var result = Run("""
            using GroveGames.Serialization;

            namespace Game;

            public class Base
            {
                [Ignore]
                public int Cached;
            }

            [Schema]
            public sealed class Child : Base
            {
                public int Own;
            }
            """);

        Assert.DoesNotContain(result.GeneratorDiagnostics, diagnostic => diagnostic.Id == "GGS013");
    }

    private static GeneratorResult Run(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Append(MetadataReference.CreateFromFile(typeof(SchemaAttribute).Assembly.Location));
        var compilation = CSharpCompilation.Create(
            "Tests",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new SchemaGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        var run = driver.GetRunResult();

        return new GeneratorResult(
            diagnostics,
            output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToImmutableArray(),
            run.GeneratedTrees.Select(tree => tree.ToString()).ToImmutableArray());
    }

    private sealed class GeneratorResult
    {
        private readonly ImmutableArray<Diagnostic> _generatorDiagnostics;
        private readonly ImmutableArray<Diagnostic> _compilationErrors;
        private readonly ImmutableArray<string> _generatedSources;

        public ImmutableArray<Diagnostic> GeneratorDiagnostics => _generatorDiagnostics;
        public ImmutableArray<Diagnostic> CompilationErrors => _compilationErrors;
        public ImmutableArray<string> GeneratedSources => _generatedSources;

        public GeneratorResult(ImmutableArray<Diagnostic> generatorDiagnostics, ImmutableArray<Diagnostic> compilationErrors, ImmutableArray<string> generatedSources)
        {
            _generatorDiagnostics = generatorDiagnostics;
            _compilationErrors = compilationErrors;
            _generatedSources = generatedSources;
        }
    }
}
