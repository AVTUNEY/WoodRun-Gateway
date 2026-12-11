using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Typedefs;

public static class CommonTypedefs
{
    public const double MaxTtl = 1e8;
    public const double MaxPort = 65535;
    public const double MaxTimeout = 2147483646;

    public static IReadOnlyList<string> AllProtocols { get; } = ["grpc", "grpcs", "http", "https", "tcp", "tls", "tls_passthrough", "udp"];

    public static IReadOnlyList<string> HttpProtocols { get; } = ["grpc", "grpcs", "http", "https"];

    public static FieldDefinition HttpMethod { get; } = new()
    {
        Type = FieldType.String,
        Match = TypedefPatterns.HttpMethod,
        Description = "A string representing an HTTP method, such as GET, POST, PUT, or DELETE. The string must contain only uppercase letters.",
    };

    public static FieldDefinition Protocol { get; } = new()
    {
        Type = FieldType.String,
        OneOf = Literals(AllProtocols),
        Description = "A string representing a protocol, such as HTTP or HTTPS.",
    };

    public static FieldDefinition Protocols { get; } = new()
    {
        Type = FieldType.Set,
        Required = true,
        Default = Literal.Json("[\"grpc\", \"grpcs\", \"http\", \"https\"]"),
        Elements = Protocol,
        Description = "A set of strings representing protocols.",
    };

    public static FieldDefinition ProtocolsHttp { get; } = Protocols with
    {
        Elements = new FieldDefinition { Type = FieldType.String, OneOf = Literals(HttpProtocols) },
        Description = "A set of strings representing HTTP protocols.",
    };

    public static FieldDefinition Port { get; } = new()
    {
        Type = FieldType.Integer,
        Between = new NumberRange(0, MaxPort),
        Description = "An integer representing a port number between 0 and 65535, inclusive.",
    };

    public static FieldDefinition Timeout { get; } = new()
    {
        Type = FieldType.Integer,
        Between = new NumberRange(0, MaxTimeout),
        Description = "An integer representing a timeout in milliseconds. Must be between 0 and 2^31-2.",
    };

    public static FieldDefinition Uuid { get; } = new()
    {
        Type = FieldType.String,
        Uuid = true,
        Auto = true,
        Description = "A string representing a UUID (universally unique identifier).",
    };

    public static FieldDefinition AutoTimestampSeconds { get; } = new()
    {
        Type = FieldType.Integer,
        Timestamp = true,
        Auto = true,
        Description = "An integer representing an automatic Unix timestamp in seconds.",
    };

    public static FieldDefinition AutoTimestampMilliseconds { get; } = new()
    {
        Type = FieldType.Number,
        Timestamp = true,
        Auto = true,
        Description = "A number representing an automatic Unix timestamp in milliseconds.",
    };

    public static FieldDefinition NoRoute { get; } = NoForeign("routes", "A reference to the 'routes' table with a null value allowed.");

    public static FieldDefinition NoService { get; } = NoForeign("services", "A reference to the 'services' table with a null value allowed.");

    public static FieldDefinition NoConsumer { get; } = NoForeign("consumers", "Custom type for representing a foreign key with a null value allowed.");

    public static FieldDefinition Name { get; } = new()
    {
        Type = FieldType.String,
        Unique = true,
        CustomValidator = TextCheck.From(NameValidators.FindNameError),
        Description = "A unique string representing a name.",
    };

    public static FieldDefinition Utf8Name { get; } = new()
    {
        Type = FieldType.String,
        Unique = true,
        CustomValidator = TextCheck.From(NameValidators.FindUtf8NameError),
        Description = "A unique string representing a UTF-8 encoded name.",
    };

    public static FieldDefinition Tag { get; } = new()
    {
        Type = FieldType.String,
        Required = true,
        CustomValidator = TextCheck.From(NameValidators.FindTagError),
        Description = "A string representing a tag.",
    };

    public static FieldDefinition Tags { get; } = new()
    {
        Type = FieldType.Set,
        Elements = Tag,
        Description = "A set of strings representing tags.",
    };

    public static FieldDefinition Capability { get; } = new()
    {
        Type = FieldType.String,
        Description = "A string representing an RPC capability.",
    };

    public static FieldDefinition SemanticVersion { get; } = new()
    {
        Type = FieldType.String,
        MatchAny = new AnyPatternRule([TypedefPatterns.VersionNumber, TypedefPatterns.VersionWithBuild], "invalid version number: must be in format of X.Y.Z"),
        MatchNone = [new PatternRule(TypedefPatterns.EmptyVersionSegment, "must not have empty version segments")],
        Description = "A string representing a semantic version number in the format X.Y.Z(-build), where X, Y, and Z are integers, plus an optional hyphen-separated build identifier.",
    };

    public static FieldDefinition Ttl { get; } = new()
    {
        Type = FieldType.Number,
        Between = new NumberRange(0, MaxTtl),
        Description = "Time-to-live value for data",
    };

    internal static IReadOnlyList<Literal> Literals(IEnumerable<string> values) => [.. values.Select(static value => (Literal)value)];

    private static FieldDefinition NoForeign(string reference, string description) => new()
    {
        Type = FieldType.Foreign,
        Reference = reference,
        Eq = Literal.Null,
        Description = description,
    };
}
