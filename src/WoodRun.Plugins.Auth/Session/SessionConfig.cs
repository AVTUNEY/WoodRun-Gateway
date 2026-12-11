namespace WoodRun.Plugins.Auth.Session;

internal sealed record SessionConfig
{
    public string? Secret { get; init; }

    public string Storage { get; init; } = SessionStorageKinds.Cookie;

    public string? Audience { get; init; } = "default";

    public double? IdlingTimeout { get; init; } = 900;

    public double? RollingTimeout { get; init; } = 3600;

    public double? AbsoluteTimeout { get; init; } = 86400;

    public double? StaleTtl { get; init; } = 10;

    public string? CookieName { get; init; } = "session";

    public string? CookiePath { get; init; } = "/";

    public string? CookieDomain { get; init; }

    public string? CookieSameSite { get; init; } = "Strict";

    public bool? CookieHttpOnly { get; init; } = true;

    public bool? CookieSecure { get; init; } = true;

    public bool? Remember { get; init; }

    public string? RememberCookieName { get; init; } = "remember";

    public double? RememberRollingTimeout { get; init; } = 604800;

    public double? RememberAbsoluteTimeout { get; init; } = 2592000;

    public IReadOnlyList<string>? ResponseHeaders { get; init; }

    public IReadOnlyList<string>? RequestHeaders { get; init; }

    public bool? ReadBodyForLogout { get; init; }

    public IReadOnlyList<string>? LogoutMethods { get; init; } = ["POST", "DELETE"];

    public string? LogoutQueryArg { get; init; } = "session_logout";

    public string? LogoutPostArg { get; init; } = "session_logout";

    public bool? HashSubject { get; init; }

    public bool? StoreMetadata { get; init; }
}
