namespace GroveGames.Serialization;

internal static class FormatterCache<T>
{
    public static IFormatter<T>? Formatter;
    public static bool AssembliesInitialized;
}
