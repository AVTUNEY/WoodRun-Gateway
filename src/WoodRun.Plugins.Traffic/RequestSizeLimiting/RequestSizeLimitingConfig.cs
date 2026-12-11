namespace WoodRun.Plugins.Traffic.RequestSizeLimiting;

internal sealed record RequestSizeLimitingConfig
{
    public long? AllowedPayloadSize { get; init; } = 128;

    public string SizeUnit { get; init; } = RequestSizeLimitingSchema.Megabytes;

    public bool RequireContentLength { get; init; }
}
