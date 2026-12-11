namespace WoodRun.Schema.Vaults;

public sealed record VaultReference(string Name, string Resource, string? Key, IReadOnlyDictionary<string, string>? Config, int? Version);
