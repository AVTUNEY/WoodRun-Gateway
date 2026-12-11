namespace WoodRun.Llm.Drivers.Gemini;

public sealed record GcpAccessToken(string Value, DateTimeOffset ExpiresAt)
{
    public static readonly TimeSpan RefreshWindow = TimeSpan.FromSeconds(60);

    public bool NeedsRefresh(DateTimeOffset now) => now + RefreshWindow >= ExpiresAt;
}
