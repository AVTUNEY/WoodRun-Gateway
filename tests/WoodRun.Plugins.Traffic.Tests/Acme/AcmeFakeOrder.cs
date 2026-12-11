namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeOrder(int id, string account, IReadOnlyList<string> domains, IReadOnlyList<int> authorizations)
{
    public int Id { get; } = id;

    public string Account { get; } = account;

    public IReadOnlyList<string> Domains { get; } = domains;

    public IReadOnlyList<int> Authorizations { get; } = authorizations;

    public string Status { get; set; } = "pending";

    public string? Chain { get; set; }

    public string? AlternateChain { get; set; }
}
