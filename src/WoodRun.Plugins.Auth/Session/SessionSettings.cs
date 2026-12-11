using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionSettings
{
    public const double TouchThreshold = 60;
    public const int CompressionThreshold = 1024;

    private const string DefaultAudience = "default";
    private const string DefaultCookieName = "session";
    private const string DefaultCookiePath = "/";
    private const string DefaultSameSite = "Lax";
    private const string SameSiteNone = "None";
    private const string DefaultRememberCookieName = "remember";
    private const string Localhost = "localhost";
    private const double DefaultIdlingTimeout = 900;
    private const double DefaultRollingTimeout = 3600;
    private const double DefaultAbsoluteTimeout = 86400;
    private const double DefaultStaleTtl = 10;
    private const double DefaultRememberRollingTimeout = 604800;
    private const double DefaultRememberAbsoluteTimeout = 2592000;

    private static readonly byte[] _processIkm = SHA256.HashData(RandomNumberGenerator.GetBytes(SessionKeys.KeySize));

    public SessionSettings(SessionConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        Audience = config.Audience ?? DefaultAudience;
        CookieName = config.CookieName ?? DefaultCookieName;
        RememberCookieName = config.RememberCookieName ?? DefaultRememberCookieName;
        CookieFlags = Flags(config);
        Keys = config.Secret is { } secret ? SessionKeys.FromSecret(secret) : new SessionKeys(_processIkm);
        IdlingTimeout = config.IdlingTimeout ?? DefaultIdlingTimeout;
        RollingTimeout = config.RollingTimeout ?? DefaultRollingTimeout;
        AbsoluteTimeout = config.AbsoluteTimeout ?? DefaultAbsoluteTimeout;
        StaleTtl = config.StaleTtl ?? DefaultStaleTtl;
        RememberRollingTimeout = config.RememberRollingTimeout ?? DefaultRememberRollingTimeout;
        RememberAbsoluteTimeout = config.RememberAbsoluteTimeout ?? DefaultRememberAbsoluteTimeout;
        Remember = config.Remember ?? false;
        UsesStorage = config.Storage == SessionStorageKinds.Database;
        HashSubject = config.HashSubject ?? false;
        StoreMetadata = config.StoreMetadata ?? false;
        RequestHeaders = SessionProperties.Resolve(config.RequestHeaders);
        ResponseHeaders = SessionProperties.Resolve(config.ResponseHeaders);
    }

    public string Audience { get; }

    public string CookieName { get; }

    public string RememberCookieName { get; }

    public string CookieFlags { get; }

    public SessionKeys Keys { get; }

    public double IdlingTimeout { get; }

    public double RollingTimeout { get; }

    public double AbsoluteTimeout { get; }

    public double StaleTtl { get; }

    public double RememberRollingTimeout { get; }

    public double RememberAbsoluteTimeout { get; }

    public bool Remember { get; }

    public bool UsesStorage { get; }

    public bool HashSubject { get; }

    public bool StoreMetadata { get; }

    public IReadOnlyList<SessionProperty> RequestHeaders { get; }

    public IReadOnlyList<SessionProperty> ResponseHeaders { get; }

    public string CookieNameFor(bool remember) => remember ? RememberCookieName : CookieName;

    private static string Flags(SessionConfig config)
    {
        var sameSite = config.CookieSameSite ?? DefaultSameSite;
        var secure = (config.CookieSecure ?? false) || sameSite == SameSiteNone;
        var flags = new StringBuilder();
        if (config.CookieDomain is { Length: > 0 } domain && domain != Localhost)
        {
            flags.Append("; Domain=").Append(domain);
        }

        flags.Append("; Path=").Append(config.CookiePath ?? DefaultCookiePath).Append("; SameSite=").Append(sameSite);
        if (secure)
        {
            flags.Append("; Secure");
        }

        if (config.CookieHttpOnly ?? true)
        {
            flags.Append("; HttpOnly");
        }

        return flags.ToString();
    }
}
