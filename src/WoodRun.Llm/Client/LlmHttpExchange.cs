namespace WoodRun.Llm.Client;

public sealed record LlmHttpExchange(int Status, byte[] Body, IReadOnlyList<KeyValuePair<string, string>> Headers)
{
    public string? Error { get; init; }

    public bool ConnectFailed { get; init; }

    public static LlmHttpExchange Failed(string error, bool connectFailed) => new(0, [], []) { Error = error, ConnectFailed = connectFailed };
}
