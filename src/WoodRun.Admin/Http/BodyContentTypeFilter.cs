using Microsoft.AspNetCore.Http;

namespace WoodRun.Admin.Http;

internal static class BodyContentTypeFilter
{
    public const string ConfigPath = "/config";

    private const string MultipleContentTypes = "Multiple Content-Type headers not allowed";
    private const string UnsupportedMediaType = "Unsupported Media Type";

    private static readonly string[] _bodyTypes = ["application/json", "multipart/form-data", "application/x-www-form-urlencoded"];
    private static readonly string[] _yamlTypes = ["application/yaml", "text/yaml"];

    public static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (!NeedsBody(context.Request.Method) || IsAccepted(context.Request))
        {
            await next(context);
            return;
        }

        if (context.Request.Headers.ContentType.Count > 1)
        {
            await AdminResponse.PlainTextAsync(context, StatusCodes.Status400BadRequest, MultipleContentTypes);
            return;
        }

        await AdminResponse.ErrorPageAsync(context, StatusCodes.Status415UnsupportedMediaType, UnsupportedMediaType);
    }

    private static bool NeedsBody(string method) => HttpMethods.IsPost(method) || HttpMethods.IsPut(method) || HttpMethods.IsPatch(method);

    private static bool IsAccepted(HttpRequest request)
    {
        var contentTypes = request.Headers.ContentType;
        if (contentTypes.Count == 0)
        {
            return request.ContentLength is null or 0;
        }

        if (contentTypes.Count > 1)
        {
            return false;
        }

        var contentType = contentTypes[0] ?? "";
        return StartsWithAny(contentType, _bodyTypes) || (AcceptsYaml(request) && StartsWithAny(contentType, _yamlTypes));
    }

    private static bool AcceptsYaml(HttpRequest request) =>
        request.Path.Value?.TrimEnd('/') is ConfigPath;

    private static bool StartsWithAny(string contentType, string[] prefixes) =>
        prefixes.Any(prefix => contentType.StartsWith(prefix, StringComparison.Ordinal));
}
