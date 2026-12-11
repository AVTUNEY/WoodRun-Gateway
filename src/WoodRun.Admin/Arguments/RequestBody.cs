using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Admin.Arguments;

internal sealed record RequestBody(RequestBodyKind Kind, string Text, JsonNode? Json, List<KeyValuePair<string, object>> Fields)
{
    private const string JsonType = "application/json";
    private const string FormType = "application/x-www-form-urlencoded";
    private const string MultipartType = "multipart/form-data";

    public static async Task<RequestBody> ReadAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var contentType = context.Request.ContentType?.ToLowerInvariant() ?? "";
        if (contentType.StartsWith(MultipartType, StringComparison.Ordinal))
        {
            return new RequestBody(RequestBodyKind.Form, "", null, await ReadMultipartAsync(context));
        }

        var text = await ReadTextAsync(context.Request);
        if (contentType.Contains(JsonType, StringComparison.Ordinal))
        {
            var json = ParseJson(text);
            return new RequestBody(json is null ? RequestBodyKind.InvalidJson : RequestBodyKind.Json, text, json, []);
        }

        if (contentType.StartsWith(FormType, StringComparison.Ordinal))
        {
            return new RequestBody(RequestBodyKind.Form, text, null, RawArguments.Parse(text));
        }

        return new RequestBody(text.Length == 0 ? RequestBodyKind.None : RequestBodyKind.Raw, text, null, []);
    }

    private static async Task<string> ReadTextAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        return await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
    }

    private static JsonNode? ParseJson(string text)
    {
        try
        {
            return JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = true });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<List<KeyValuePair<string, object>>> ReadMultipartAsync(HttpContext context)
    {
        var fields = new List<KeyValuePair<string, object>>();
        var form = await context.Request.ReadFormAsync(context.RequestAborted);
        foreach (var (name, values) in form)
        {
            fields.Add(new(name, values.Count == 1 ? values[0] ?? "" : ToTable(values)));
        }

        foreach (var file in form.Files)
        {
            using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8);
            fields.Add(new(file.Name, await reader.ReadToEndAsync(context.RequestAborted)));
        }

        return fields;
    }

    private static LuaTable ToTable(IEnumerable<string?> values)
    {
        var table = new LuaTable();
        foreach (var value in values)
        {
            table.Append(value ?? "");
        }

        return table;
    }
}
