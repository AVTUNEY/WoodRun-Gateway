using WoodRun.Configuration.Network;

namespace WoodRun.Configuration.Validation;

internal sealed class ProxyServerCheck : IConfigurationCheck
{
    public const string Property = "proxy_server";

    private const string Http = "http";
    private const string Https = "https";

    public void Check(ValidationContext context)
    {
        if (context.Values.GetString(Property) is not { } proxyServer)
        {
            return;
        }

        var error = Validate(UrlParser.Parse(proxyServer));
        if (error is not null)
        {
            context.AddError(error);
        }
    }

    private static string? Validate(ParsedUrl? parsed) => parsed switch
    {
        null => "proxy_server is invalid: invalid url",
        { Scheme: null } => "proxy_server missing scheme",
        { Scheme: not (Http or Https) } => "proxy_server only supports \"http\" and \"https\", got " + parsed.Scheme,
        { Host: null } => "proxy_server missing host",
        { Fragment: not null } or { Query: not null } or { Parameters: not null } => "fragments, query strings or parameters are meaningless in proxy configuration",
        _ => null,
    };
}
