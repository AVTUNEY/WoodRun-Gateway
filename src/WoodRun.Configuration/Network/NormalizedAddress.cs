namespace WoodRun.Configuration.Network;

internal sealed record NormalizedAddress(AddressType Type, string Host, int? Port);
