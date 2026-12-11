namespace WoodRun.Plugins.Observability.Datadog;

internal static class DatadogConsumer
{
    public static string? Id(string? identifier, MetricsConsumer? consumer)
    {
        var id = ConsumerIdentifiers.Resolve(identifier, consumer);
        return identifier == ConsumerIdentifiers.ConsumerId ? id?.Replace('-', '_') : id;
    }
}
