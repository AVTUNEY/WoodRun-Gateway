using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace WoodRun.Admin.Http;

internal static class RawPath
{
    public static string[] Segments(HttpContext context)
    {
        var target = context.Features.Get<IHttpRequestFeature>()?.RawTarget ?? context.Request.Path.Value ?? "";
        var query = target.IndexOf('?', StringComparison.Ordinal);
        var path = query < 0 ? target : target[..query];
        return path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    }
}
