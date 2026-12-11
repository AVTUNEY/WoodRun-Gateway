using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionSchema
{
    public const string Name = "session";

    private static readonly IReadOnlyList<Literal> _sameSite = ["Strict", "Lax", "None", "Default"];
    private static readonly IReadOnlyList<Literal> _headers = ["id", "audience", "subject", "timeout", "idling-timeout", "rolling-timeout", "absolute-timeout"];
    private static readonly IReadOnlyList<Literal> _logoutMethods = ["GET", "POST", "DELETE"];

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.NoConsumer with { Name = "consumer" },
            CommonTypedefs.Protocols with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    new FieldDefinition { Name = "secret", Type = FieldType.String, Required = false, Default = SessionSecrets.Generate(), Encrypted = true, Referenceable = true, Description = "The secret that is used in keyed HMAC generation." },
                    new FieldDefinition { Name = "storage", Type = FieldType.String, OneOf = [SessionStorageKinds.Cookie, SessionStorageKinds.Database], Default = SessionStorageKinds.Cookie, Description = "Determines where the session data is stored. `woodrun`: Stores encrypted session data into WoodRun's current database strategy; the cookie will not contain any session data. `cookie`: Stores encrypted session data within the cookie itself." },
                    Text("audience", "default", "The session audience, which is the intended target application. For example `\"my-application\"`."),
                    Number("idling_timeout", 900, "The session cookie idle time, in seconds."),
                    Number("rolling_timeout", 3600, "The session cookie rolling timeout, in seconds. Specifies how long the session can be used until it needs to be renewed."),
                    Number("absolute_timeout", 86400, "The session cookie absolute timeout, in seconds. Specifies how long the session can be used until it is no longer valid."),
                    Number("stale_ttl", 10, "The duration, in seconds, after which an old cookie is discarded, starting from the moment when the session becomes outdated and is replaced by a new one."),
                    Text("cookie_name", "session", "The name of the cookie."),
                    Text("cookie_path", "/", "The resource in the host where the cookie is available."),
                    new FieldDefinition { Name = "cookie_domain", Type = FieldType.String, Description = "The domain with which the cookie is intended to be exchanged." },
                    new FieldDefinition { Name = "cookie_same_site", Type = FieldType.String, Default = "Strict", OneOf = _sameSite, Description = "Determines whether and how a cookie may be sent with cross-site requests." },
                    Flag("cookie_http_only", true, "Applies the `HttpOnly` tag so that the cookie is sent only to a server."),
                    Flag("cookie_secure", true, "Applies the Secure directive so that the cookie may be sent to the server only with an encrypted request over the HTTPS protocol."),
                    Flag("remember", false, "Enables or disables persistent sessions."),
                    Text("remember_cookie_name", "remember", "Persistent session cookie name. Use with the `remember` configuration parameter."),
                    Number("remember_rolling_timeout", 604800, "The persistent session rolling timeout window, in seconds."),
                    Number("remember_absolute_timeout", 2592000, "The persistent session absolute timeout limit, in seconds."),
                    Headers("response_headers"),
                    Headers("request_headers"),
                    new FieldDefinition { Name = "read_body_for_logout", Type = FieldType.Boolean, Default = false },
                    new FieldDefinition { Name = "logout_methods", Type = FieldType.Set, Default = Literal.Json("""["POST", "DELETE"]"""), Elements = new FieldDefinition { Type = FieldType.String, OneOf = _logoutMethods }, Description = "A set of HTTP methods that the plugin will respond to." },
                    Text("logout_query_arg", "session_logout", "The query argument passed to logout requests."),
                    Text("logout_post_arg", "session_logout", "The POST argument passed to logout requests. Do not change this property."),
                    Flag("hash_subject", false, "Whether to hash or not the subject when store_metadata is enabled."),
                    Flag("store_metadata", false, "Whether to also store metadata of sessions, such as collecting data of sessions for a specific audience belonging to a specific subject."),
                ],
                ShorthandFields = SessionShorthands.All,
            },
        ],
    };

    private static FieldDefinition Text(string name, string fallback, string description) =>
        new() { Name = name, Type = FieldType.String, Default = fallback, Description = description };

    private static FieldDefinition Number(string name, double fallback, string description) =>
        new() { Name = name, Type = FieldType.Number, Default = fallback, Description = description };

    private static FieldDefinition Flag(string name, bool fallback, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Default = fallback, Description = description };

    private static FieldDefinition Headers(string name) => new()
    {
        Name = name,
        Type = FieldType.Set,
        Elements = new FieldDefinition { Type = FieldType.String, OneOf = _headers },
        Description = "List of information to include, as headers, in the response to the downstream.",
    };
}
