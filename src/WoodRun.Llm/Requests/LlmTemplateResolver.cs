namespace WoodRun.Llm.Requests;

internal sealed class LlmTemplateResolver(ILlmRequestValues request)
{
    private const string Opening = "$(";
    private const char Closing = ')';
    private const char Separator = '.';

    public string? Error { get; private set; }

    public string? Apply(string? value)
    {
        if (value is null || Error is not null)
        {
            return value;
        }

        var start = value.IndexOf(Opening, StringComparison.Ordinal);
        var end = start < 0 ? -1 : value.IndexOf(Closing, start + Opening.Length);
        if (end < 0)
        {
            return value;
        }

        var parts = value[(start + Opening.Length)..end].Split(Separator);
        if (parts.Length != 2)
        {
            Error = string.Concat("cannot parse expression for field '", value, "'");
            return value;
        }

        return Evaluate(parts[0], parts[1]) is { } evaluated
            ? string.Concat(value.AsSpan(0, start), evaluated, value.AsSpan(end + 1))
            : value;
    }

    private string? Evaluate(string source, string key)
    {
        var (evaluated, error) = source switch
        {
            "uri_captures" => (request.GetUriCapture(key), null),
            "headers" => (request.GetHeader(key), null),
            "query_params" => (request.GetQueryArgument(key), null),
            _ => ((string?)null, string.Concat("source '", source, "' is not supported")),
        };
        if (error is null && evaluated is null)
        {
            error = string.Concat(source, " key ", key, " was not provided");
        }

        Error = error;
        return evaluated;
    }
}
