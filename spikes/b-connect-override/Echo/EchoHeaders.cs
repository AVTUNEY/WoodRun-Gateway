namespace WoodRun.Spikes.ConnectOverride.Echo;

internal static class EchoHeaders
{
    public const string Sni = "X-Echo-Sni";
    public const string Host = "X-Echo-Host";
    public const string Connection = "X-Echo-Connection";
    public const string Port = "X-Echo-Port";
    public const string Protocol = "X-Echo-Protocol";
    public const string SniItemKey = "echo.sni";
    public const string NoSni = "none";
    public const string PlainConnection = "plain";
}
