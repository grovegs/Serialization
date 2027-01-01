namespace GroveGames.Serialization.Generator.Models;

internal sealed record SchemaMemberModel
{
    private readonly string _memberName;
    private readonly string _fieldName;
    private readonly TypeShape _shape;
    private readonly int _parameterIndex;
    private readonly bool _isInitOnly;

    public string MemberName => _memberName;
    public string FieldName => _fieldName;
    public TypeShape Shape => _shape;
    public int ParameterIndex => _parameterIndex;
    public bool IsInitOnly => _isInitOnly;

    public SchemaMemberModel(string memberName, string fieldName, TypeShape shape, int parameterIndex, bool isInitOnly)
    {
        _memberName = memberName;
        _fieldName = fieldName;
        _shape = shape;
        _parameterIndex = parameterIndex;
        _isInitOnly = isInitOnly;
    }
}
