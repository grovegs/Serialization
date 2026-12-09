namespace GroveGames.Serialization.Generator.Models;

internal sealed record SchemaMemberModel(string MemberName, string FieldName, TypeShape Shape, int ParameterIndex, bool IsInitOnly);
