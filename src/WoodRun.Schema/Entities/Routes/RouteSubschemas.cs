using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Routes;

internal static class RouteSubschemas
{
    private const string ExpressionField = "expression";
    private const string StreamProtocolsText = "'tcp', 'tls', 'tls_passthrough' or 'udp'";

    public static IReadOnlyList<KeyValuePair<string, SchemaDefinition>> Create(RouterFlavor flavor, IRouteSyntaxValidator syntax)
    {
        var expressions = flavor == RouterFlavor.Expressions;
        var http = Http(expressions);
        var stream = Stream(expressions, syntax);
        var grpc = Grpc(expressions);
        return
        [
            new("http", http),
            new("https", http),
            new("tcp", stream),
            new("tls", stream),
            new("udp", stream),
            new("tls_passthrough", stream),
            new("grpc", grpc),
            new("grpcs", grpc),
        ];
    }

    private static SchemaDefinition Http(bool expressions) => new()
    {
        Name = "http",
        Fields = expressions
            ? []
            :
            [
                RouterTypedefs.NoSources with { Name = "sources", Err = "cannot set 'sources' when 'protocols' is 'http' or 'https'" },
                RouterTypedefs.NoDestinations with { Name = "destinations", Err = "cannot set 'destinations' when 'protocols' is 'http' or 'https'" },
            ],
        EntityChecks =
        [
            new ConditionalAtLeastOneOfCheck
            {
                IfField = "protocols",
                IfMatch = new FieldDefinition { Contains = "https" },
                ThenAtLeastOneOf = WithExpression(["methods", "hosts", "headers", "paths", "snis"], expressions),
                ThenErr = "must set one of %s when 'protocols' is 'https'",
                ElseMatch = new FieldDefinition { Contains = "http" },
                ElseThenAtLeastOneOf = WithExpression(["methods", "hosts", "headers", "paths"], expressions),
                ElseThenErr = "must set one of %s when 'protocols' is 'http'",
            },
        ],
    };

    private static SchemaDefinition Stream(bool expressions, IRouteSyntaxValidator syntax) => new()
    {
        Name = "tcp",
        Fields =
        [
            RouterTypedefs.NoMethods with { Name = "methods", Err = "cannot set 'methods' when 'protocols' is " + StreamProtocolsText },
            RouterTypedefs.NoHosts with { Name = "hosts", Err = "cannot set 'hosts' when 'protocols' is " + StreamProtocolsText },
            RouterTypedefs.NoPaths(syntax) with { Name = "paths", Err = "cannot set 'paths' when 'protocols' is " + StreamProtocolsText },
            RouterTypedefs.NoHeaders with { Name = "headers", Err = "cannot set 'headers' when 'protocols' is " + StreamProtocolsText },
        ],
        EntityChecks =
        [
            ProtocolsRequire(["tcp", "tls", "udp"], WithExpression(["sources", "destinations", "snis"], expressions), "must set one of %s when 'protocols' is 'tcp', 'tls' or 'udp'"),
            ProtocolsRequire(["tls_passthrough"], WithExpression(["snis"], expressions), "must set snis when 'protocols' is 'tls_passthrough'"),
        ],
    };

    private static SchemaDefinition Grpc(bool expressions) => new()
    {
        Name = "grpc",
        Fields =
        [
            RouteFields.Flag("strip_path", false, "When matching a Route via one of the paths, strip the matching prefix from the upstream request URL.") with
            {
                Ne = true,
                Err = "cannot set 'strip_path' when 'protocols' is 'grpc' or 'grpcs'",
            },
            RouterTypedefs.NoMethods with { Name = "methods", Err = "cannot set 'methods' when 'protocols' is 'grpc' or 'grpcs'" },
            .. expressions
                ? Array.Empty<FieldDefinition>()
                :
                [
                    RouterTypedefs.NoSources with { Name = "sources", Err = "cannot set 'sources' when 'protocols' is 'grpc' or 'grpcs'" },
                    RouterTypedefs.NoSources with { Name = "destinations", Err = "cannot set 'destinations' when 'protocols' is 'grpc' or 'grpcs'" },
                ],
        ],
        EntityChecks =
        [
            new ConditionalAtLeastOneOfCheck
            {
                IfField = "protocols",
                IfMatch = new FieldDefinition { Contains = "grpcs" },
                ThenAtLeastOneOf = WithExpression(["hosts", "headers", "paths", "snis"], expressions),
                ThenErr = "must set one of %s when 'protocols' is 'grpcs'",
                ElseMatch = new FieldDefinition { Contains = "grpc" },
                ElseThenAtLeastOneOf = WithExpression(["hosts", "headers", "paths"], expressions),
                ElseThenErr = "must set one of %s when 'protocols' is 'grpc'",
            },
        ],
    };

    private static ConditionalAtLeastOneOfCheck ProtocolsRequire(IReadOnlyList<string> protocols, IReadOnlyList<string> fields, string error) => new()
    {
        IfField = "protocols",
        IfMatch = new FieldDefinition { Elements = new FieldDefinition { Type = FieldType.String, OneOf = CommonTypedefs.Literals(protocols) } },
        ThenAtLeastOneOf = fields,
        ThenErr = error,
    };

    private static IReadOnlyList<string> WithExpression(IReadOnlyList<string> fields, bool expressions) =>
        expressions ? [.. fields, ExpressionField] : fields;
}
