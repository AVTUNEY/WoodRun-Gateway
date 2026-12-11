using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Tests.Support;

internal static class CloudDriverRequests
{
    public static PluginContext Plugin(string path = "/", string query = "")
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Features.Get<IHttpRequestFeature>()!.RawTarget = path + query;
        return new PluginContext(http, ConfigSnapshot.Empty, "request", null);
    }

    public static string Header(PluginContext context, string name) => context.Http.Request.Headers[name].ToString();
}
