namespace GroveGames.Serialization;

public sealed class FormatterRegistrar
{
    private readonly Dictionary<Type, Func<Action>> _formatters;

    internal FormatterRegistrar()
    {
        _formatters = [];
    }

    public FormatterRegistrar AddFormatter<T>(IFormatter<T> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);

        if (_formatters.ContainsKey(typeof(T)))
        {
            throw new InvalidOperationException($"{typeof(T)} already has a formatter.");
        }

        _formatters.Add(typeof(T), () => Prepare(formatter));
        return this;
    }

    internal void Commit()
    {
        var publishers = new List<Action>(_formatters.Count);

        foreach (var prepare in _formatters.Values)
        {
            publishers.Add(prepare());
        }

        foreach (var publish in publishers)
        {
            publish();
        }
    }

    private static Action Prepare<T>(IFormatter<T> formatter)
    {
        var existing = Volatile.Read(ref FormatterCache<T>.Formatter);

        if (existing != null)
        {
            if (existing.GetType() == formatter.GetType())
            {
                return static () => { };
            }

            throw new InvalidOperationException($"{typeof(T)} already has a formatter.");
        }

        return () => Volatile.Write(ref FormatterCache<T>.Formatter, formatter);
    }
}
