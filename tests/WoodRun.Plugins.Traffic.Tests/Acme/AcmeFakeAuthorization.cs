namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeAuthorization(int id, string domain, string token)
{
    public int Id { get; } = id;

    public string Domain { get; } = domain;

    public string Token { get; } = token;

    public string Status { get; set; } = "pending";

    public string? Error { get; set; }
}
