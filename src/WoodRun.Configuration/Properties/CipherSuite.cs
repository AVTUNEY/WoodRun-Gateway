namespace WoodRun.Configuration.Properties;

internal sealed record CipherSuite(string Protocols, string? Ciphers, string? DhParams, string PreferServerCiphers);
