namespace GroveGames.Serialization.Generator.Models;

internal sealed record RegisteredMemberModel
{
    private readonly string _memberName;
    private readonly string _typeName;
    private readonly LocationInfo? _location;

    public string MemberName => _memberName;
    public string TypeName => _typeName;
    public LocationInfo? Location => _location;

    public RegisteredMemberModel(string memberName, string typeName, LocationInfo? location)
    {
        _memberName = memberName;
        _typeName = typeName;
        _location = location;
    }
}
