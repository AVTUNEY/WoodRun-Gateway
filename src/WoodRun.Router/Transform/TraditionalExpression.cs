using System.Text;

namespace WoodRun.Router.Transform;

public static class TraditionalExpression
{
    private const string Tilde = "~";
    private const string RegexHeaderPrefix = "~*";

    public static string Build(RouteMatchFields route)
    {
        ArgumentNullException.ThrowIfNull(route);
        if (route.Expression is not null)
        {
            return route.Expression;
        }

        var buffer = new StringBuilder();
        AppendSnis(buffer, route);
        AppendPart(buffer, NetworkExpressions.For("net.src.ip", "net.src.port", route.Sources));
        AppendPart(buffer, NetworkExpressions.For("net.dst.ip", "net.dst.port", route.Destinations));
        if (route.IsStream)
        {
            return buffer.ToString();
        }

        AppendPart(buffer, ExpressionText.ForField("http.method", route.Methods, static _ => ExpressionText.OpEqual));
        AppendPart(buffer, Hosts(route.Hosts));
        AppendPart(buffer, ExpressionText.ForField("http.path", route.Paths, PathOperator, PathValue));
        AppendPart(buffer, Headers(route.Headers));
        return buffer.ToString();
    }

    public static bool IsRegexPath(string path) => path.StartsWith(Tilde, StringComparison.Ordinal);

    private static void AppendSnis(StringBuilder buffer, RouteMatchFields route)
    {
        var snis = ExpressionText.ForField("tls.sni", route.Snis, SniOperator, SniValue);
        if (snis is null)
        {
            return;
        }

        var protocol = route.IsStream ? "tls" : "https";
        AppendPart(buffer, $"(net.protocol != r#\"{protocol}\"#{ExpressionText.Or}{snis})");
    }

    private static void AppendPart(StringBuilder buffer, string? part)
    {
        if (part is not null)
        {
            ExpressionText.Append(buffer, ExpressionText.And, part, first: false);
        }
    }

    private static string SniOperator(string sni) => sni switch
    {
        ['*', ..] => ExpressionText.OpPostfix,
        [.., '*'] => ExpressionText.OpPrefix,
        _ => ExpressionText.OpEqual,
    };

    private static string SniValue(string op, string sni)
    {
        if (op == ExpressionText.OpPrefix)
        {
            return sni[..^1];
        }

        var trimmed = sni.Length > 1 && sni[^1] == '.' ? sni[..^1] : sni;
        return op == ExpressionText.OpPostfix ? trimmed[1..] : trimmed;
    }

    private static string PathOperator(string path) => IsRegexPath(path) ? ExpressionText.OpRegex : ExpressionText.OpPrefix;

    private static string PathValue(string op, string path) =>
        op == ExpressionText.OpRegex ? "^" + path[1..].Replace("?<", "?P<", StringComparison.Ordinal) : path;

    private static string? Hosts(IReadOnlyList<string>? hosts)
    {
        if (hosts is null || hosts.Count == 0)
        {
            return null;
        }

        var buffer = new StringBuilder("(");
        for (var index = 0; index < hosts.Count; index++)
        {
            var (splitHost, port) = HostPort.Split(hosts[index]);
            var host = splitHost!;
            var (op, value) = host switch
            {
                ['*', ..] => (ExpressionText.OpPostfix, host[1..]),
                [.., '*'] => (ExpressionText.OpPrefix, host[..^1]),
                _ => (ExpressionText.OpEqual, host),
            };
            var text = $"http.host {op} r#\"{value}\"#";
            if (port is not null)
            {
                text = $"({text}{ExpressionText.And}net.dst.port {ExpressionText.OpEqual} {port})";
            }

            ExpressionText.Append(buffer, ExpressionText.Or, text, index == 0);
        }

        return buffer.Append(')').ToString();
    }

    private static string? Headers(IReadOnlyList<KeyValuePair<string, IReadOnlyList<string>>>? headers)
    {
        if (headers is null || headers.Count == 0)
        {
            return null;
        }

        var all = new StringBuilder();
        foreach (var (name, values) in headers)
        {
            var single = new StringBuilder("(");
            var field = "any(lower(http.headers." + ExpressionText.AsciiLower(name.Replace('-', '_')) + "))";
            for (var index = 0; index < values.Count; index++)
            {
                var value = values[index];
                var regex = value.StartsWith(RegexHeaderPrefix, StringComparison.Ordinal);
                var op = regex ? ExpressionText.OpRegex : ExpressionText.OpEqual;
                var text = ExpressionText.Escape(ExpressionText.AsciiLower(regex ? value[2..] : value));
                ExpressionText.Append(single, ExpressionText.Or, $"{field} {op} {text}", index == 0);
            }

            ExpressionText.Append(all, ExpressionText.And, single.Append(')').ToString(), first: false);
        }

        return all.ToString();
    }
}
