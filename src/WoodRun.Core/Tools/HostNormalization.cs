namespace WoodRun.Core.Tools;

public sealed record HostNormalization(NormalizedHost? Host, string? Error)
{
    public bool IsValid => Host is not null;

    public static HostNormalization Ok(NormalizedHost host) => new(host, null);

    public static HostNormalization Fail(string error) => new(null, error);
}
