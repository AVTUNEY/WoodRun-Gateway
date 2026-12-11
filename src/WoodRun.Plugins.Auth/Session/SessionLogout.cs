using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionLogout
{
    public static async ValueTask<bool> IsRequestedAsync(PluginContext context, SessionConfig config)
    {
        var method = context.Request.Method;
        if (config.LogoutMethods is not { } methods || !Contains(methods, method))
        {
            return false;
        }

        if (config.LogoutQueryArg is { } queryArg && !context.Request.GetQueryArgument(queryArg).IsMissing)
        {
            return true;
        }

        if (config.ReadBodyForLogout != true || config.LogoutPostArg is not { } postArg || !ReadsBody(method))
        {
            return false;
        }

        var body = await context.Request.GetBodyAsync();
        return body.AsObject is { } arguments && arguments.TryGetPropertyValue(postArg, out var value) && IsTruthy(value);
    }

    private static bool ReadsBody(string method) => method is "DELETE" or "PATCH" or "POST" or "PUT";

    private static bool IsTruthy(JsonNode? value) => value is not JsonValue flag || flag.GetValueKind() != JsonValueKind.False;

    private static bool Contains(IReadOnlyList<string> methods, string method)
    {
        foreach (var candidate in methods)
        {
            if (candidate == method)
            {
                return true;
            }
        }

        return false;
    }
}
