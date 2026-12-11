namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeRedisSession
{
    public bool Authenticated { get; set; }

    public string Database { get; set; } = "0";
}
