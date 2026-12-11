namespace WoodRun.Plugins.Observability;

internal static class ConsumerIdentifiers
{
    public const string ConsumerId = "consumer_id";
    public const string CustomId = "custom_id";
    public const string Username = "username";

    public static IReadOnlyList<string> Names { get; } = [ConsumerId, CustomId, Username];

    public static string? Resolve(string? identifier, MetricsConsumer? consumer) => identifier switch
    {
        ConsumerId => consumer?.Id,
        CustomId => consumer?.CustomId,
        Username => consumer?.Username,
        _ => null,
    };
}
