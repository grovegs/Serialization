namespace GroveGames.Serialization.Generator.Models;

internal sealed record TypeShape
{
    private readonly ShapeKind _kind;
    private readonly string _typeName;
    private readonly string? _numberType;
    private readonly TypeShape? _element;
    private readonly bool _isValueType;
    private readonly string? _formatterName;

    public ShapeKind Kind => _kind;
    public string TypeName => _typeName;
    public string? NumberType => _numberType;
    public TypeShape? Element => _element;
    public bool IsValueType => _isValueType;
    public string? FormatterName => _formatterName;

    public TypeShape(ShapeKind kind, string typeName, string? numberType, TypeShape? element, bool isValueType, string? formatterName)
    {
        _kind = kind;
        _typeName = typeName;
        _numberType = numberType;
        _element = element;
        _isValueType = isValueType;
        _formatterName = formatterName;
    }
}
