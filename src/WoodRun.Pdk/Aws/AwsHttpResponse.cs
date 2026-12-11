namespace WoodRun.Pdk.Aws;

public sealed record AwsHttpResponse(int Status, IReadOnlyList<KeyValuePair<string, string[]>> Headers, byte[]? Body)
{
    public string? Header(string name)
    {
        foreach (var (key, values) in Headers)
        {
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
            {
                return values.Length == 1 ? values[0] : null;
            }
        }

        return null;
    }

    public static IReadOnlyList<KeyValuePair<string, string[]>> ReadHeaders(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        var headers = new List<KeyValuePair<string, string[]>>();
        foreach (var (name, values) in response.Headers.NonValidated)
        {
            headers.Add(new(name, [.. values]));
        }

        foreach (var (name, values) in response.Content.Headers.NonValidated)
        {
            headers.Add(new(name, [.. values]));
        }

        return headers;
    }
}
