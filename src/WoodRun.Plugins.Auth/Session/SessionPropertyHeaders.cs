using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionPropertyHeaders
{
    public static void SetRequestHeaders(PluginContext context, SessionState session)
    {
        foreach (var property in session.Settings.RequestHeaders)
        {
            if (SessionProperties.Value(session, property) is { } value)
            {
                context.ServiceRequest.SetHeader(SessionProperties.HeaderName(property), value);
            }
        }
    }

    public static void SetResponseHeaders(PluginContext context, SessionState session)
    {
        foreach (var property in session.Settings.ResponseHeaders)
        {
            if (SessionProperties.Value(session, property) is { } value)
            {
                context.Response.SetHeader(SessionProperties.HeaderName(property), value);
            }
        }
    }
}
