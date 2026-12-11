namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeSettings
{
    public Uri? ValidationTarget { get; set; }

    public bool ExternalAccountRequired { get; init; }

    public string EabKid { get; init; } = "eab-kid-1";

    public byte[] EabKey { get; init; } = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16];

    public int RejectNextNonces { get; set; }
}
