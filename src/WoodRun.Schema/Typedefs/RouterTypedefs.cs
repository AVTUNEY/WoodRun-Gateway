using WoodRun.Core.Routing;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Entities.Routes;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Schema.Typedefs;

public static class RouterTypedefs
{
    public static FieldDefinition Sources { get; } = Endpoints("A set of sources, each of which is a record with at least one of 'ip' or 'port'.");

    public static FieldDefinition NoSources { get; } = Sources with { Eq = Literal.Null, Description = "A null value representing no sources." };

    public static FieldDefinition Destinations { get; } = Endpoints("A set of destinations, each of which is a record with at least one of 'ip' or 'port'.");

    public static FieldDefinition NoDestinations { get; } = Destinations with { Eq = Literal.Null, Description = "A null value representing no destinations." };

    public static FieldDefinition Methods { get; } = new()
    {
        Type = FieldType.Set,
        Elements = CommonTypedefs.HttpMethod,
        Description = "A set of strings representing HTTP methods. Each method must be a valid HTTP method.",
    };

    public static FieldDefinition NoMethods { get; } = Methods with { Eq = Literal.Null, Description = "A null value representing no methods." };

    public static FieldDefinition Hosts { get; } = new()
    {
        Type = FieldType.Array,
        Elements = new FieldDefinition
        {
            Type = FieldType.String,
            MatchAll = [new PatternRule(TypedefPatterns.AtMostOneWildcard, "invalid wildcard: must have at most one wildcard")],
            MatchAny = new AnyPatternRule(
                [TypedefPatterns.LeftmostWildcard, TypedefPatterns.RightmostWildcard, TypedefPatterns.NoWildcard],
                "invalid wildcard: must be placed at leftmost or rightmost label"),
            CustomValidator = TextCheck.From(HostValidators.FindHostWithWildcardsError),
        },
        Description = "An array of strings representing hosts. A valid host is a string containing one or more labels separated by periods, with at most one wildcard label ('*')",
    };

    public static FieldDefinition NoHosts { get; } = Hosts with { Eq = Literal.Null, Description = "A null value representing no hosts." };

    public static FieldDefinition Headers { get; } = new()
    {
        Type = FieldType.Map,
        Keys = NetworkTypedefs.HeaderName,
        Values = new FieldDefinition { Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.String } },
        Description = "A map of header names to arrays of header values.",
    };

    public static FieldDefinition NoHeaders { get; } = Headers with { Eq = Literal.Null, Description = "A null value representing no headers." };

    public static FieldDefinition RouterPath(IRouteSyntaxValidator syntax)
    {
        ArgumentNullException.ThrowIfNull(syntax);
        return new FieldDefinition
        {
            Type = FieldType.String,
            MatchAny = new AnyPatternRule([TypedefPatterns.FixedPath, TypedefPatterns.RegexPath], "should start with: / (fixed path) or ~/ (regex path)"),
            MatchNone = [new PatternRule(TypedefPatterns.EmptySegments, NetworkTypedefs.EmptySegmentsError)],
            CustomValidator = TextCheck.From(path => PathValidators.FindRouterPathError(path, syntax)),
            Description = "A string representing a router path. It must start with a forward slash ('/') for a fixed path, or the sequence '~/' for a regex path. It must not have empty segments.",
        };
    }

    public static FieldDefinition RouterPaths(IRouteSyntaxValidator syntax) => new()
    {
        Type = FieldType.Array,
        Elements = RouterPath(syntax),
        Description = "An array of strings representing router paths.",
    };

    public static FieldDefinition NoPaths(IRouteSyntaxValidator syntax) =>
        RouterPaths(syntax) with { Eq = Literal.Null, Description = "A null value representing no router paths." };

    private static FieldDefinition Endpoints(string description) => new()
    {
        Type = FieldType.Set,
        Elements = new FieldDefinition
        {
            Type = FieldType.Record,
            Fields =
            [
                NetworkTypedefs.IpOrCidr with { Name = "ip" },
                CommonTypedefs.Port with { Name = "port" },
            ],
            EntityChecks = [new AtLeastOneOfCheck(["ip", "port"])],
        },
        Description = description,
    };
}
