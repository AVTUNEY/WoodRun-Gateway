using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Schema.Errors;

namespace WoodRun.Admin.Http;

internal static class AdminResponse
{
    public const string JsonContentType = "application/json; charset=utf-8";
    public const string NotFoundMessage = "Not found";
    public const string MethodNotAllowedMessage = "Method not allowed";
    public const string UnexpectedErrorMessage = "An unexpected error occurred";
    public const string RequestIdItem = "woodrun.request_id";

    private const string HtmlContentType = "text/html";
    private const string NginxHtmlContentType = "text/html; charset=UTF-8";
    private const string PlainTextContentType = "text/plain; charset=utf-8";

    private static readonly JsonWriterOptions _writerOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static Task JsonAsync(HttpContext context, int status, JsonNode body) =>
        WriteAsync(context, status, JsonContentType, Serialize(body));

    public static Task MessageAsync(HttpContext context, int status, string message) =>
        JsonAsync(context, status, new JsonObject { ["message"] = message });

    public static Task ErrorAsync(HttpContext context, DaoError error) =>
        error.HttpStatus == StatusCodes.Status500InternalServerError
            ? UnexpectedAsync(context)
            : JsonAsync(context, error.HttpStatus, error.ToJson());

    public static Task NotFoundAsync(HttpContext context) => MessageAsync(context, StatusCodes.Status404NotFound, NotFoundMessage);

    public static Task ErrorNotFoundAsync(HttpContext context) => JsonAsync(context, StatusCodes.Status404NotFound, new JsonObject
    {
        ["message"] = NotFoundMessage,
        ["request_id"] = context.Items[RequestIdItem] as string,
    });

    public static Task MethodNotAllowedAsync(HttpContext context) =>
        MessageAsync(context, StatusCodes.Status405MethodNotAllowed, MethodNotAllowedMessage);

    public static Task UnexpectedAsync(HttpContext context) =>
        MessageAsync(context, StatusCodes.Status500InternalServerError, UnexpectedErrorMessage);

    public static Task EmptyAsync(HttpContext context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }

    public static Task PlainTextAsync(HttpContext context, int status, string text) =>
        WriteAsync(context, status, PlainTextContentType, Encoding.UTF8.GetBytes(text));

    public static Task ErrorPageAsync(HttpContext context, int status, string reason)
    {
        var page = $"<html>\n<head><title>{status} {reason}</title></head>\n<body>\n<center><h1>{status} {reason}</h1></center>\n</body>\n</html>\n";
        return WriteAsync(context, status, HtmlContentType, Encoding.UTF8.GetBytes(page));
    }

    public static Task NginxPageAsync(HttpContext context, int status, string reason)
    {
        var page = $"<html>\r\n<head><title>{status} {reason}</title></head>\r\n<body>\r\n<center><h1>{status} {reason}</h1></center>\r\n</body>\r\n</html>\r\n";
        return WriteAsync(context, status, NginxHtmlContentType, Encoding.UTF8.GetBytes(page));
    }

    public static byte[] Serialize(JsonNode body)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer, _writerOptions))
        {
            body.WriteTo(writer);
        }

        return buffer.ToArray();
    }

    private static async Task WriteAsync(HttpContext context, int status, string contentType, byte[] body)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = contentType;
        context.Response.ContentLength = body.Length;
        if (HttpMethods.IsHead(context.Request.Method))
        {
            return;
        }

        await context.Response.Body.WriteAsync(body, context.RequestAborted);
    }
}
