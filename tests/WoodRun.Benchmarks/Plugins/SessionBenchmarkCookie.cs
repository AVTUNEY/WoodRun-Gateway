using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;
using WoodRun.Plugins.Auth.Session;

namespace WoodRun.Benchmarks.Plugins;

internal static class SessionBenchmarkCookie
{
    private const string Secret = "session-secret-for-benchmarks";
    private const string CredentialId = "1c8b0d4f-6e2a-4f3b-9c7d-0e1f2a3b4c5d";

    public static string Plugin => $$$"""{"name":"session","config":{"secret":"{{{Secret}}}","idling_timeout":0}}""";

    public static string Issue(string consumerId)
    {
        var session = new SessionState(new SessionSettings(new SessionConfig { Secret = Secret, IdlingTimeout = 0 }), TimeProvider.System);
        session.Data.SetData(consumerId, CredentialId, null);
        session.Data.Subject = "bob";
        var context = new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "benchmark", null);
        if (new SessionHeaderFilterSteps(null, NullLogger.Instance).Save(session, context) is { } error)
        {
            throw new InvalidOperationException(error);
        }

        var cookie = context.Http.Response.Headers.SetCookie.ToString();
        return cookie[..cookie.IndexOf(';', StringComparison.Ordinal)];
    }
}
