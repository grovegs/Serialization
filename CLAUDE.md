# CLAUDE.md

## Commands

```bash
dotnet build
dotnet format
dotnet test
dotnet pack -c Release
```

## Code Rules

- Use initializers only in constructor bodies, not field declarations (except for static constants and simple static readonly values)
- Use zero-allocation APIs (Span\<T\>, ReadOnlySpan\<T\>, stackalloc, etc.) when available
- net10.0 supports most optimizations natively
- netstandard2.1 includes Span\<T\>/ReadOnlySpan\<T\> natively
- For netstandard2.1: use official NuGet packages only when needed (e.g., `System.Threading.Channels`, `Microsoft.Bcl.TimeProvider`)
- When no official package exists, write polyfills in `Polyfills/` using C# 14 extension members
- Follow `.editorconfig` naming: `_camelCase` for private fields, `s_camelCase` for static, `IPascalCase` for interfaces
- Seal implementation classes unless designed for inheritance
- One top-level type per file, named after the type, in tests and sandboxes too
- No primary constructors: keep state in private `_camelCase` fields assigned in a normal constructor
- Interface-first design for public APIs
- Use readonly for fields that don't change after construction
- Use ArgumentNullException.ThrowIfNull(), ArgumentOutOfRangeException.ThrowIfGreaterThan(), and ObjectDisposedException.ThrowIf() for validation
- For thread-safe classes: use volatile int \_disposed with Interlocked for disposal
- For single-threaded classes: use bool \_disposed
- Create separate concurrent implementations when thread safety is needed (e.g., ObjectPool vs ConcurrentObjectPool)
- Only use volatile and Interlocked when concurrent access is required

## Performance Rules

- Avoid LINQ in hot paths (use for loops instead)
- Prefer structs for small data types (< 16 bytes)
- Use ArrayPool\<T\> for temporary buffers
- Use stackalloc for small allocations (< 1KB)
- Use FrozenDictionary/FrozenSet for read-only lookups after initialization
- Use ImmutableArray for immutable collections
- Use List\<T\> for mutable collections
- Prefer ValueTask over Task when result is often synchronous

## Testing Rules

- Use xUnit v3
- No mocking frameworks (no Moq)
- Create private test doubles as nested classes within test files
- Name test doubles with "Test" prefix (e.g., TestLogProcessor)
- Make test doubles private sealed nested classes
- Test file names mirror source file names with "Tests" suffix
- Each test file must be self-contained
- Use AAA pattern (Arrange-Act-Assert)
- Test method naming: MethodName_Condition_Expected

## Architecture

- Core library targets: `net10.0` (AOT enabled) and `netstandard2.1`
- Polyfills in `Polyfills/` folder for netstandard2.1 compatibility
- Unity package extends core via `netstandard2.1` dependency
- Godot addon extends core via `net10.0` dependency

## Unity/Godot Engine Code Rules

- Never throw C# exceptions (ArgumentNullException, ArgumentException, etc.) in engine implementations
- Use engine-specific error handling instead:
    - Unity: `Debug.LogError()`, `Debug.LogWarning()`, `Debug.Assert()`
    - Godot: `GD.PushError()`, `GD.PushWarning()`, `GD.Assert()`
- Check parameters for null and provide fallback values with engine logging
- Example Unity: `if (settings == null) { Debug.LogError("Settings cannot be null"); settings = CreateInstance<Settings>(); }`
- Example Godot: `if (settings == null) { GD.PushError("Settings cannot be null"); settings = new(); }`

## Unity/Godot Configuration Patterns

**Unity Settings:**

- Use ScriptableObject for project-wide settings (stored in Assets/Settings/)
- Use EditorBuildSettings.AddConfigObject() for runtime access
- Settings provider in Editor/ folder using UI Toolkit (PropertyField, VisualElement)
- No singletons - settings accessed via GetOrCreate()
- No Resources.Load() - EditorBuildSettings.TryGetConfigObject() for runtime
- Factory accepts settings instance for DI-friendly architecture

**Unity C# Configuration:**

- Unity projects must include `csc.rsp` file in `Assets/` directory to enable C# 10 features:

    ```text
    -langversion:10
    -nullable:enable
    ```

- This enables nullable reference types and C# 10 language features (pattern matching, global usings, etc.)
- Required for compatibility with the core library that uses modern C# features
- The `csc.rsp` file is in the Unity project, not the package root (Unity compiles the project, not individual packages)

**Godot Settings:**

- Use Resource for project-wide settings (stored at res://addons/)
- Resource path registered in ProjectSettings for runtime access
- [GlobalClass] partial class inheriting from Resource
- No singletons - settings accessed via GetOrCreate()
- ResourceLoader.Load() for runtime (path from ProjectSettings)
- Factory accepts settings instance for DI-friendly architecture
- Optional: Reference same resource via [Export] in nodes for DI

## Serialization Design

Settled decisions. Ask before changing any of them.

- **Names, not keys.** Every public field and property is serialized under its camelCase name in every format. There is no key attribute; `[Ignore]` excludes a member.
- **Formatters register at startup, cached per type.** Each type's formatter lives in the static `FormatterCache<T>`, published once and read with `Volatile.Read`. Generated code registers each assembly at startup through `Formatters.Register` (public but hidden from IntelliSense), which builds a `FormatterRegistrar` that only the library constructs and commits all or nothing. There is no reflection or assembly scanning; on a miss, `Formatters` registers the core `DataValue` formatters and calls `RuntimeHelpers.RunModuleConstructor` on the assemblies of the type and its generic arguments, outside the lock, so DLLs compiled outside Unity still register. Serializers take no constructor arguments.
- **One serializer per format.** `JsonSerializer`, `MessagePackSerializer` and `CsvSerializer` implement `ISerializer`. Readers, writers, `IDocumentReader` (which rejects trailing data) and the `IFormat` conversion contract are internal.
- **Output is `IBufferWriter<byte>`.** A `ByteBuffer` is written directly; any other buffer writer receives the bytes from a thread-static scratch `ByteBuffer` in one copy, so the MessagePack writer can still back-patch headers.
- **No versions, no migrations.** A serializer writes only the value and reads only the value: no envelope in any format, no version on `[Schema]` or `[Formatter]`, no registry of versions. Versioning works only where the reader is at least as new as the writer, which holds for stored data and not on a network, so it belongs to GroveGames.Database, which writes its own version in front of each stored value and runs its own `IMigration<T>` on a `DataValue` read with `Deserialize<DataValue>`. The diagnostic ids GGS005, GGS007, GGS009, GGS010, GGS011 and GGS014 belonged to versioning and are not reused.
- **Struct readers and writers.** Formatter methods are generic over `TWriter : struct, IFormatWriter` and `TReader : struct, IFormatReader` so calls are direct under IL2CPP. Pass them by `ref`; never copy them.
- **Zero allocation on serialize and convert.** Deserialize allocates only the resulting objects. Strings in conversion go through `ReadStringUtf8` and `WriteStringUtf8`. CSV allocates per call and is excluded from this rule.
- **Malformed input throws `FormatException`.** Readers never read out of range, never overflow the stack (nesting stops at 63 levels) and reject trailing data. Tests truncate payloads at every byte.
- **CSV is tabular only.** The root is a list of flat rows; nested objects throw `NotSupportedException`. Cells are untyped text, so a `DataValue` tree keeps them as `DataKind.Text` and parses them on demand.
- **Non-finite numbers in JSON** are written as the strings `"NaN"`, `"Infinity"` and `"-Infinity"`, so the output stays valid JSON.
- **Floats in text formats round-trip.** On netstandard2.1 (Unity's Mono and IL2CPP) `Utf8Formatter` formats like `ToString("G")`, which drops digits, and rejects `'R'` and `'G'` with a precision, so `FloatText` formats `"R"` into a stack `char` span, which is shortest round-trip there and allocates nothing, then copies the ASCII. Modern .NET's `Utf8Formatter` already writes the shortest round-trip form.
- **MessagePack counts are checked.** A container that declared a count and closed with a different number of items throws `InvalidOperationException` at write time.

## Source Generator

- `src/GroveGames.Serialization.Generator` is a `netstandard2.0` incremental generator on Microsoft.CodeAnalysis 4.3.1, the newest version Unity's compiler accepts. It is packed into the core NuGet package under `analyzers/dotnet/cs`.
- A schema type is read in one of two ways. With only assignable members, the formatter creates it with the parameterless constructor and assigns each field as it is read, so a missing field keeps the constructor's value. When a constructor parameter sets a readonly field or get-only property, or the type has an init-only property, the formatter reads every member into a local first and then creates the object: constructor arguments and init-only properties get the local (the type's default when the field is missing), other members are assigned only when the field was present. A parameterized constructor is used only when every parameter matches a member by name (ignoring case) and type and at least one of them is the only way to set its member, so types that worked before are created as before.
- For each `[Schema]` type it emits an internal `{Type}Formatter : ISchemaFormatter<T>` with a static `Instance`, so recursive types work. Nested schema types are called directly; other types go through `Formatters.Get<T>()`.
- It emits one internal static `{AssemblyName}FormatterRegistration` per assembly that registers every schema type and every `[Formatter]` class, and a `ListFormatter<T>` for each. When the compilation references `UnityEngine.RuntimeInitializeOnLoadMethodAttribute`, its `Register` method is marked with it (`SubsystemRegistration`), plus `UnityEditor.InitializeOnLoadMethod` when available; otherwise it is a `[ModuleInitializer]`, with an internal polyfill of the attribute when the target lacks it. Registering the same formatter type again does nothing, so entering play mode without a domain reload does not register twice. Registration problems the generator can see (two formatters for one type, including a `[Formatter]` for a generated `List<T>`) are compile errors, because a failed registration drops every formatter of the assembly.
- Generated code uses `#nullable disable`, block namespaces and `global::` names, and has no comments, so it compiles under Unity's C# version.
- Models in the generator are records, with explicit fields and a normal constructor, over `EquatableArray<T>` so they compare by value, never Roslyn symbols, to keep the pipeline cacheable.

## Unity Package

- Formatters for Unity types are in `Runtime/` and registered at startup by `UnityFormatterRegistration`.
- Unity.Mathematics formatters are in `Integrations/Unity.Mathematics/`, compiled only when `com.unity.mathematics` is installed, and registered the same way by `MathematicsFormatterRegistration`.
- The GroveGames.DependencyInjection integration is in `Integrations/GroveGames.DependencyInjection/` and adds `AddSerialization()`.
- Every file and folder in the package needs a `.meta` with a 32-character lowercase hex GUID.

## Agent Skills

- The rules for game code that uses this package are an agent skill. Its source is `skills/grovegames-serialization/`: `SKILL.md` holds the rules that apply everywhere, `unity.md` holds only what differs in Unity. It is optional.
- The release writes the skill the Unity package ships, the same way it copies the README and the license: `SKILL.md` followed by `unity.md`, when there is one. Never edit the copy under `Skills~/`; the next release replaces it.
- The NuGet package ships `skills/grovegames-serialization/SKILL.md` as it is.
