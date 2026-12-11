namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed record LdapAuthConfig
{
    public string LdapHost { get; init; } = "";

    public int LdapPort { get; init; } = 389;

    public bool Ldaps { get; init; }

    public bool StartTls { get; init; }

    public bool VerifyLdapHost { get; init; }

    public string BaseDn { get; init; } = "";

    public string Attribute { get; init; } = "";

    public double CacheTtl { get; init; } = 60;

    public bool HideCredentials { get; init; }

    public double? Timeout { get; init; } = 10000;

    public double? Keepalive { get; init; } = 60000;

    public string? Anonymous { get; init; }

    public string? HeaderType { get; init; } = "ldap";

    public string? Realm { get; init; }
}
