namespace WoodRun.Router.Atc.Runtime;

public sealed class AtcMatch
{
    public string Id { get; set; } = "";

    public Dictionary<string, string> Matches { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, string> Captures { get; } = new(StringComparer.Ordinal);
}
