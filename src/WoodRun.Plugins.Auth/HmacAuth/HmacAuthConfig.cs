namespace WoodRun.Plugins.Auth.HmacAuth;

internal sealed record HmacAuthConfig
{
    public bool HideCredentials { get; init; }

    public double ClockSkew { get; init; } = 300;

    public string? Anonymous { get; init; }

    public bool ValidateRequestBody { get; init; }

    public IReadOnlyList<string> EnforceHeaders { get; init; } = [];

    public IReadOnlyList<string> Algorithms { get; init; } = HmacAuthSchema.Algorithms;

    public string? Realm { get; init; }
}
