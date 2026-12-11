namespace WoodRun.EchoUpstream;

public sealed record EchoRequest(
    string Method,
    string Target,
    string Version,
    IReadOnlyList<KeyValuePair<string, string>> Headers,
    byte[] Body,
    bool WasChunked)
{
    public IEnumerable<string> HeaderValues(string name)
    {
        foreach (var header in Headers)
        {
            if (header.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                yield return header.Value;
            }
        }
    }

    public string? FirstHeader(string name) => HeaderValues(name).FirstOrDefault();

    public bool WantsClose()
    {
        var connection = FirstHeader("Connection");
        if (connection is not null)
        {
            return connection.Contains("close", StringComparison.OrdinalIgnoreCase);
        }

        return Version == "HTTP/1.0";
    }
}
