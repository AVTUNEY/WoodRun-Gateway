using System.Text.RegularExpressions;
using WoodRun.Core;

namespace WoodRun.Router.Transform;

public static partial class RouteExpressions
{
    private const string NetPort = "net.port";

    private static readonly Dictionary<string, string> _protocolOverrides = new(StringComparer.Ordinal)
    {
        ["tls_passthrough"] = "tcp",
        ["grpc"] = "http",
        ["grpcs"] = "https",
    };

    public static string ForFlavor(RouteMatchFields route, RouterFlavor flavor)
    {
        ArgumentNullException.ThrowIfNull(route);
        return flavor == RouterFlavor.Expressions ? ForExpressionsFlavor(route) : TraditionalExpression.Build(route);
    }

    public static string Amended(RouteMatchFields route)
    {
        ArgumentNullException.ThrowIfNull(route);
        var expression = TraditionalExpression.Build(route);
        return expression.Contains(NetPort, StringComparison.Ordinal) ? NetPortField().Replace(expression, "net.dst.port$2$3") : expression;
    }

    private static string ForExpressionsFlavor(RouteMatchFields route)
    {
        var expression = Amended(route);
        var protocols = route.Protocols;
        if (protocols is ["https" or "tls" or "tls_passthrough"])
        {
            return expression;
        }

        var clause = ExpressionText.ForField("net.protocol", protocols, static _ => ExpressionText.OpEqual, static (_, protocol) => _protocolOverrides.GetValueOrDefault(protocol, protocol));
        return clause is null ? expression : expression + ExpressionText.And + clause;
    }

    [GeneratedRegex(@"(net\.port)([ \t\n\x0B\f\r]*)([=><!])", RegexOptions.CultureInvariant)]
    private static partial Regex NetPortField();
}
