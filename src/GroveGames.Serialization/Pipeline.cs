namespace GroveGames.Serialization;

internal static class Pipeline
{
    public static T? Read<T, TReader>(ref TReader reader)
        where TReader : struct, IDocumentReader
    {
        var result = Formatters.Get<T>().Read(ref reader);
        reader.EndDocument();
        return result;
    }

    public static void Convert<T, TReader, TWriter>(ref TReader reader, ref TWriter writer)
        where TReader : struct, IDocumentReader
        where TWriter : struct, IFormatWriter
    {
        Formatters.Get<T>().Transcode(ref reader, ref writer);
        reader.EndDocument();
    }
}
