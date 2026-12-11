using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal static class SessionRequests
{
    public static PluginContext Context(string method = "GET", string? cookie = null, string query = "", string? body = null, string? contentType = null)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = method;
        http.Request.Path = "/";
        http.Request.QueryString = new QueryString(query);
        http.Features.Get<IHttpRequestFeature>()!.RawTarget = string.Concat("/", query);
        if (cookie is not null)
        {
            http.Request.Headers.Cookie = cookie;
        }

        if (body is not null)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(body);
            http.Request.Body = new MemoryStream(bytes);
            http.Request.ContentLength = bytes.Length;
            http.Request.ContentType = contentType;
        }

        return new PluginContext(http, ConfigSnapshot.Empty, "request", null);
    }
}
