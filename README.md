# GroveGames.Serialization

High-performance JSON, MessagePack and CSV serialization for .NET, Unity and Godot, with conversion between formats.

[![Build Status](https://github.com/grovegs/Serialization/actions/workflows/release.yml/badge.svg)](https://github.com/grovegs/Serialization/actions/workflows/release.yml)
[![Checks](https://github.com/grovegs/Serialization/actions/workflows/checks.yml/badge.svg)](https://github.com/grovegs/Serialization/actions/workflows/checks.yml)
[![Latest Release](https://img.shields.io/github/v/release/grovegs/Serialization)](https://github.com/grovegs/Serialization/releases/latest)
[![NuGet](https://img.shields.io/nuget/v/GroveGames.Serialization)](https://www.nuget.org/packages/GroveGames.Serialization)

---

## Features

- **Three formats, one model**: JSON, MessagePack and CSV read and write the same types through the same formatter.
- **Zero-allocation serialization**: Writers are structs over a reusable `ByteBuffer`. Deserializing allocates only the resulting objects.
- **Format conversion**: Convert JSON, MessagePack and CSV into each other without creating the objects.
- **Safe on corrupt data**: Malformed or truncated input throws `FormatException` and never reads out of range or overflows the stack.
- **No configuration**: Formatters register themselves the first time a type is used. Serializers need no setup, and finding a formatter is a static field read.
- **Unity integration**: Formatters for Unity and Unity.Mathematics types, plus a GroveGames.DependencyInjection integration.

## .NET

Install via NuGet:

```bash
dotnet add package GroveGames.Serialization
```

### Schema Types

Mark a type with `[Schema]` and the bundled source generator writes its formatter at compile time, with no reflection at runtime:

```csharp
[Schema]
public sealed class PlayerSave
{
    public string? Name;
    public int Level;
    public long Gold;
    public List<Item>? Items;

    [Ignore]
    public int Cached;
}
```

Every public field and every public property with a public getter and setter, declared on the type itself, is serialized under its camelCase name (`Gold` → `gold`, `URLPath` → `urlPath`), in declaration order. `[Ignore]` excludes a member. Members inherited from a base class are not saved, and the generator warns about each (GGS013).

### Immutable Types

A schema type can be immutable. Readonly fields and properties without a public setter are saved when the type has a public or internal constructor whose parameters match its members by name, ignoring case, and by type. Init-only properties are saved too.

```csharp
[Schema]
public readonly struct Reward
{
    public readonly string? Id;
    public readonly int Amount;

    public Reward(string? id, int amount)
    {
        Id = id;
        Amount = amount;
    }
}
```

- The constructor is used only when it sets at least one member that cannot be set another way; among several, the one with the most parameters is used. Otherwise the type is created with its parameterless constructor, as before.
- Members the constructor does not take are set after it: init-only properties in the object initializer, other fields and properties by assignment.
- A field missing from the data reaches a constructor parameter or an init-only property as the default of its type (`null`, `0`), not as the value a field initializer or the constructor would give it. An assigned member keeps that value.
- A readonly field or get-only property that no constructor parameter matches is not saved, and the generator warns about it (GGS013).
- Init-only properties need `System.Runtime.CompilerServices.IsExternalInit`, which netstandard2.1 and Unity do not have; declare it yourself there, or use readonly fields and a constructor.

Supported member types: `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `float`, `double`, `string`, enums, `Nullable<T>`, other `[Schema]` types (classes or structs), `List<T>`, `T[]`, `Dictionary<string, T>`, `DataValue`, `Guid`, `DateTime`, `DateTimeOffset` and `TimeSpan`. Any other type, such as Unity's `Vector3`, uses the formatter registered for it.

The generator also registers every schema type and a `ListFormatter<T>` for each. Nothing needs to be called: the registration runs when the assembly starts.

| Diagnostic | Severity | Meaning                                                                                                                                                                |
| ---------- | -------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| GGS001     | Error    | Nested and generic types cannot be schema types                                                                                                                        |
| GGS002     | Error    | Two members map to the same field name                                                                                                                                 |
| GGS003     | Error    | A member type is not supported, including `ulong`                                                                                                                      |
| GGS004     | Warning  | A member's type has no `[Schema]` and no `[Formatter]` in this assembly, and is not from a package that registers its own (UnityEngine, Unity.Mathematics, GroveGames) |
| GGS006     | Error    | A schema class is abstract, or has no parameterless constructor and no constructor whose parameters match its members                                                  |
| GGS008     | Error    | A `[Formatter]` class is not a valid formatter                                                                                                                         |
| GGS012     | Error    | A type has more than one formatter, including a `[Formatter]` for a generated `List<T>`                                                                                |
| GGS013     | Warning  | A public member is not saved: it is inherited, or it is readonly or has no public setter and no constructor parameter matches it                                       |

### Type Schemas

Generated formatters describe their type at runtime:

```csharp
TypeSchema schema = Formatters.GetSchema<PlayerSave>();
FieldType level = schema.Fields[schema.IndexOf("level")].Type;
ulong fingerprint = schema.Fingerprint;
```

`FieldType` gives the declared kind (`Bool`, `Int32`, `Int64`, `Single`, `Double`, `String`, `Array`, `Map`, `Object` or `Any`), whether it is nullable, the element type of arrays and maps, and the CLR type of objects. The fingerprint changes whenever a field name or type changes, so storage can detect a schema change that was not given a new version.

### Custom Formatters

A type can also have a hand-written `IFormatter<T>`. Mark it with `[Formatter]` and the generator registers it with its list formatter:

```csharp
[Formatter]
internal sealed class PointFormatter : IFormatter<Point>
{
}
```

A formatter needs a parameterless constructor and must be public or internal. See the Unity package's formatters for complete examples.

### Registration

The generator writes the registration of each assembly's `[Schema]` types and `[Formatter]` classes at compile time, and runs it at startup: with `RuntimeInitializeOnLoadMethod` (and `InitializeOnLoadMethod` in the editor) when the assembly is compiled by Unity, and with a module initializer everywhere else. There is no reflection or assembly scanning. In Unity, a DLL that was compiled outside Unity is registered the first time one of its types is used, because Unity does not run module initializers on its own.

`Formatters.Get<T>()` and `GetSchema<T>()` return what is registered for a type. Each type's registration is cached in a static field, so a lookup is a field read.

Each type has exactly one formatter. Registering the same formatter class again, such as from a registration method that two startup hooks both call, does nothing. Registering a different formatter for a registered type throws, naming the type.

### Serializing

```csharp
var json = new JsonSerializer();
var messagePack = new MessagePackSerializer();
var csv = new CsvSerializer();

byte[] bytes = messagePack.Serialize(save);
PlayerSave? loaded = messagePack.Deserialize<PlayerSave>(bytes);

var buffer = new ByteBuffer();
json.Serialize(save, buffer);
```

`Serialize(value, IBufferWriter<byte>)` writes into any buffer writer; a `ByteBuffer` you own and reuse is written with no allocation, and any other buffer writer receives the bytes in one copy. `Serialize(value)` returns a new `byte[]`, and there are `Stream` overloads.

### Converting

```csharp
var toJson = new Converter(messagePack, json);
byte[] jsonBytes = toJson.Convert<PlayerSave>(bytes);
```

### Versions

This package has no notion of versions or migrations: it maps a type to bytes and back, and what is written is only the value. That fits data whose reader and writer change together, such as a request and its response. Stored data, where a newer build reads what an older one wrote, is versioned and migrated by [GroveGames.Database](https://github.com/grovegs/Database).

Any format can be read into a `DataValue` tree with `Deserialize<DataValue>`, changed by field name and written back, which is what a migration works on.

### Formats

| Format      | Shape                            | Notes                                                                                               |
| ----------- | -------------------------------- | --------------------------------------------------------------------------------------------------- |
| JSON        | Objects keyed by camelCase names | `NaN` and infinities are written as the strings `"NaN"`, `"Infinity"` and `"-Infinity"`.            |
| MessagePack | Maps keyed by name strings       | Floats are 32-bit (`0xca`), doubles 64-bit (`0xcb`).                                                |
| CSV         | The root is a list of flat rows  | Nested objects and lists throw `NotSupportedException`. A leading UTF-8 byte order mark is skipped. |

Values: `int`, `long`, `float`, `double`, `bool`, `string`, nested objects, lists and `null`. Floats and doubles in JSON and CSV are written so they read back as the same value on every runtime, including Unity's.

`Guid`, `DateTime`, `DateTimeOffset` and `TimeSpan` are strings in every format: `Guid` as `6f9619ff-8b86-d011-b42d-00c04fc964ff`, `DateTime` and `DateTimeOffset` in ISO 8601 round-trip form (`2026-10-09T10:30:15.2500000Z`), which keeps the `DateTimeKind` or offset, and `TimeSpan` as `[-][d.]hh:mm:ss[.fffffff]`. They are formatted and parsed as UTF-8 without allocating. Reading also accepts any form .NET parses with the invariant culture, such as `2026-10-09`, so hand-written JSON and CSV work.

### Core Components

- **`ISerializer`**: `JsonSerializer`, `MessagePackSerializer` and `CsvSerializer`
- **`IConverter`** / **`Converter`**: Converts data between two serializers without creating objects
- **`Formatters`**: The formatter and schema registered for each type
- **`[Formatter]`**: Registers a hand-written formatter
- **`[Schema]`**: Generates a formatter, a `TypeSchema` and a registration method at compile time
- **`IFormatter<T>`** / **`ISchemaFormatter<T>`**: Writes, reads and transcodes one type over any format; schema formatters also describe the type
- **`TypeSchema`** / **`SchemaField`** / **`FieldType`**: Runtime description of a type's fields
- **`DataValue`** / **`DataObject`** / **`DataArray`**: A tagged value type and its containers, for schema-less data and for changing data by field name
- **`ListFormatter<T>`**: Formatter for a `List<T>` root
- **`ByteBuffer`**: Growable, reusable `IBufferWriter<byte>`

## Unity

Install the core through [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) (`GroveGames.Serialization`), then add the package to `Packages/manifest.json`:

```json
{
    "dependencies": {
        "com.grovegames.serialization": "https://github.com/grovegs/Serialization.git?path=src/GroveGames.Serialization.Unity/Packages/com.grovegames.serialization"
    }
}
```

### Unity Formatters

The package registers `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect` and `Bounds` at startup, and `float2`, `float3`, `float4`, `int2`, `int3` and `quaternion` when `com.unity.mathematics` is installed, each with its list formatter. Each value is an object of named components, such as `{"x":1,"y":2,"z":3}`, so it is not supported in CSV rows.

### Dependency Injection

With [GroveGames.DependencyInjection](https://github.com/grovegs/DependencyInjection) installed, register the three serializers in an installer:

```csharp
builder.AddSerialization();
```

Inject `JsonSerializer`, `MessagePackSerializer` or `CsvSerializer` where you need them.

## Godot

Download the Godot addon from the [latest release](https://github.com/grovegs/Serialization/releases/latest) and extract it to your project's `addons` folder. The core API is the same as in .NET.

## Architecture

- **Struct readers and writers**: Formatters are generic over `TWriter : struct, IFormatWriter` and `TReader : struct, IFormatReader`, so every per-value call is direct, including under IL2CPP.
- **Pre-encoded names**: `FieldTable` stores field names as UTF-8, so writers never encode them and readers match them without allocating. Generated readers check the field after the previous one first, so fields in written order match in one comparison.
- **Sized collections**: Lists are created with the element count when the format stores it, as MessagePack and CSV do.
- **No intermediate tree**: Data is read straight into the object. A `DataValue` tree is built only when you deserialize into `DataValue`, and its scalars are stored inline without allocating.
- **Bounded nesting**: Readers stop at 63 levels of nesting and throw `FormatException`.

## Development

```bash
dotnet test
```

This runs the core tests and the source generator tests, which CI runs as two jobs.

The Unity package tests run from `sandbox/UnityApplication` with the Unity Test Runner. Before opening the sandbox the first time, build the core library and the generator into it, because the package cannot compile until they exist:

```bash
cd sandbox/UnityApplication
dotnet build ../../src/GroveGames.Serialization -c Release -f netstandard2.1 -o Assets/Plugins
dotnet build ../../src/GroveGames.Serialization.Generator -c Release -o Assets/Plugins/Analyzers
```

After that, `Grove Games > Plugin Builder > Build` rebuilds both and labels the generator as a Roslyn analyzer.

---

## Contributing

Contributions are welcome. Please read the [contribution guide](https://github.com/grovegs/.github/blob/main/CONTRIBUTING.md) first.

---

## License

Copyright © Grove Games. GroveGames.Serialization is open source under the [MIT license](LICENSE).

[![Grove Games](https://raw.githubusercontent.com/grovegs/.github/main/images/grove-games.svg)](https://grove.gs)
