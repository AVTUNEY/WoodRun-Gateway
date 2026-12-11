namespace WoodRun.Pdk.Requests;

public sealed class QueryArgs
{
    public const int DefaultMaximum = 100;

    private QueryArgs(IReadOnlyList<QueryArgument> arguments) => Arguments = arguments;

    public static QueryArgs Empty { get; } = new([]);

    public IReadOnlyList<QueryArgument> Arguments { get; }

    public static QueryArgs Parse(string? query, int maximum = DefaultMaximum)
    {
        if (string.IsNullOrEmpty(query))
        {
            return Empty;
        }

        var arguments = new List<QueryArgument>();
        foreach (var part in query.Split('&'))
        {
            if (arguments.Count >= maximum)
            {
                break;
            }

            if (part.Length == 0)
            {
                continue;
            }

            var equals = part.IndexOf('=', StringComparison.Ordinal);
            var name = UriDecoding.Unescape(equals < 0 ? part : part[..equals]);
            if (name.Length == 0)
            {
                continue;
            }

            arguments.Add(new QueryArgument(name, equals < 0 ? null : UriDecoding.Unescape(part[(equals + 1)..])));
        }

        return new QueryArgs(arguments);
    }

    public QueryValue Get(string name)
    {
        List<string?>? values = null;
        foreach (var argument in Arguments)
        {
            if (argument.Name == name)
            {
                (values ??= []).Add(argument.Value);
            }
        }

        return values is null ? QueryValue.Missing : new QueryValue(values);
    }
}
