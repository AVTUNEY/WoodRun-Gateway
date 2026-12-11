using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal static class BodyTransform
{
    public static async ValueTask ApplyAsync(PluginContext context, CompiledTransforms transforms, TemplateEnvironment environment)
    {
        var contentType = context.Request.GetHeader("Content-Type");
        var kind = KindOf(contentType);
        if (kind is null || !transforms.HasBody)
        {
            return;
        }

        var body = Encoding.UTF8.GetString(await context.Request.GetRawBodyAsync(context.Http.RequestAborted));
        var transformed = kind switch
        {
            RequestBodyReader.Json => JsonBody(body, transforms, environment),
            RequestBodyReader.Multipart => MultipartBody.Transform(body, contentType, transforms, environment),
            _ => FormBody(body, transforms, environment),
        };
        if (transformed is not null)
        {
            context.ServiceRequest.SetRawBody(Encoding.UTF8.GetBytes(transformed));
        }
    }

    public static string? KindOf(string? contentType)
    {
        var lower = contentType?.ToLowerInvariant();
        return lower switch
        {
            null => null,
            _ when lower.Contains(RequestBodyReader.Json, StringComparison.Ordinal) => RequestBodyReader.Json,
            _ when lower.Contains(RequestBodyReader.Multipart, StringComparison.Ordinal) => RequestBodyReader.Multipart,
            _ when lower.Contains(RequestBodyReader.FormUrlEncoded, StringComparison.Ordinal) => RequestBodyReader.FormUrlEncoded,
            _ => null,
        };
    }

    private static string? JsonBody(string body, CompiledTransforms transforms, TemplateEnvironment environment)
    {
        JsonNode? parsed;
        try
        {
            parsed = body.Length > 0 ? JsonNode.Parse(body) : null;
        }
        catch (JsonException)
        {
            return null;
        }

        if (parsed is not JsonObject and not null)
        {
            return null;
        }

        var parameters = parsed as JsonObject ?? [];
        var changed = JsonFields.Apply(parameters, body.Length > 0, transforms, environment);
        return changed ? CjsonText.Encode(parameters, escapeForwardSlash: false, emptyArrayAsObject: false) : null;
    }

    private static string? FormBody(string body, CompiledTransforms transforms, TemplateEnvironment environment)
    {
        var parameters = ArgTable.From(QueryArgs.Parse(body));
        var hasBody = body.Length > 0;
        var changed = false;
        foreach (var entry in hasBody ? transforms.RemoveBody : [])
        {
            parameters.Remove(entry.Name);
            changed = true;
        }

        foreach (var entry in hasBody ? transforms.RenameBody : [])
        {
            changed = parameters.Rename(entry.Name, entry.Render(environment) ?? "") || changed;
        }

        if (hasBody)
        {
            changed |= parameters.SetText(transforms.ReplaceBody, environment, replace: true);
        }

        changed |= parameters.SetText(transforms.AddBody, environment, replace: false);
        foreach (var entry in transforms.AppendBody)
        {
            parameters.Append(entry.Name, entry.Render(environment) ?? "");
            changed = true;
        }

        return changed ? parameters.Encode(sorted: false) : null;
    }
}
