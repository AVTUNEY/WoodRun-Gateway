using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Routes;

internal static class RoutesDefinition
{
    public const string Name = "routes";

    private const double MaxPriority = 70368744177663;

    private static readonly FieldDefinition _hostHeaderFreeName = NetworkTypedefs.HeaderName with
    {
        MatchNone = [new PatternRule(TypedefPatterns.HostHeader, "cannot contain 'host' header, which must be specified in the 'hosts' attribute")],
    };

    public static SchemaDefinition Create(RouterFlavor flavor, IRouteSyntaxValidator syntax) => new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        EndpointKey = "name",
        Workspaceable = true,
        SubschemaKey = "protocols",
        Fields = [.. CommonFields(flavor, syntax), .. ExpressionFields(flavor)],
        EntityChecks = Checks(flavor, syntax),
    };

    private static IReadOnlyList<FieldDefinition> CommonFields(RouterFlavor flavor, IRouteSyntaxValidator syntax) =>
    [
        CommonTypedefs.Uuid with { Name = "id" },
        CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
        CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
        CommonTypedefs.Utf8Name with { Name = "name" },
        RouteFields.Protocols,
        RouteFields.HttpsRedirectStatusCode,
        RouteFields.Flag("strip_path", true, "When matching a Route via one of the paths, strip the matching prefix from the upstream request URL."),
        RouteFields.Flag("preserve_host", false, "When matching a Route via one of the hosts domain names, use the request Host header in the upstream request headers."),
        RouteFields.Flag("request_buffering", true, "Whether to enable request body buffering or not. With HTTP 1.1."),
        RouteFields.Flag("response_buffering", true, "Whether to enable response body buffering or not."),
        CommonTypedefs.Tags with { Name = "tags" },
        RouteFields.Service,
        new FieldDefinition
        {
            Name = "snis",
            Type = FieldType.Set,
            Elements = flavor == RouterFlavor.Traditional ? NetworkTypedefs.Sni : NetworkTypedefs.WildcardHost,
            Description = "A list of SNIs that match this Route.",
        },
        RouterTypedefs.Sources with { Name = "sources" },
        RouterTypedefs.Destinations with { Name = "destinations" },
        RouterTypedefs.Methods with { Name = "methods" },
        RouterTypedefs.Hosts with { Name = "hosts" },
        RouterTypedefs.RouterPaths(syntax) with { Name = "paths" },
        RouterTypedefs.Headers with { Name = "headers", Keys = _hostHeaderFreeName },
        RouteFields.RegexPriority,
        RouteFields.PathHandling,
    ];

    private static IReadOnlyList<FieldDefinition> ExpressionFields(RouterFlavor flavor) => flavor != RouterFlavor.Expressions
        ? []
        :
        [
            new FieldDefinition { Name = "expression", Type = FieldType.String, Description = "The route expression." },
            new FieldDefinition
            {
                Name = "priority",
                Type = FieldType.Integer,
                Between = new NumberRange(0, MaxPriority),
                Required = true,
                Default = 0,
                Description = "A number used to specify the matching order for expression routes. The higher the `priority`, the sooner an route will be evaluated. This field is ignored unless `expression` field is set.",
            },
        ];

    private static List<EntityCheck> Checks(RouterFlavor flavor, IRouteSyntaxValidator syntax)
    {
        List<EntityCheck> checks =
        [
            new ConditionalCheck
            {
                IfField = "protocols",
                IfMatch = new FieldDefinition
                {
                    Elements = new FieldDefinition { Type = FieldType.String, NotOneOf = CommonTypedefs.Literals(["grpcs", "https", "tls", "tls_passthrough"]) },
                },
                ThenField = "snis",
                ThenMatch = new FieldDefinition { LenEq = 0 },
                ThenErr = "'snis' can only be set when 'protocols' is 'grpcs', 'https', 'tls' or 'tls_passthrough'",
            },
            new CustomEntityCheck(["path_handling"], static _ => CheckResult.Ok),
        ];
        if (flavor != RouterFlavor.Traditional)
        {
            checks.Add(new CustomEntityCheck(RouteSyntaxCheck.FieldSources, entity => new RouteSyntaxCheck(flavor, syntax).Check(entity))
            {
                RunWithMissingFields = true,
            });
        }

        return checks;
    }
}
