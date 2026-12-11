using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class PluginPatch(EntityResponder responder)
{
    public const string EntityName = "plugins";

    private const string NameField = "name";

    public async Task<WriteRequest?> ReadOrRespondAsync(HttpContext context, AdminEntity plugins, string pluginKey)
    {
        if (await WriteArguments.ReadBodyOrRespondAsync(context) is not { } body)
        {
            return null;
        }

        if (!HasName(body))
        {
            var selected = await responder.Store.SelectAsync(plugins, EntityKey.FromPath(pluginKey), context.RequestAborted);
            if (selected.Error is { } error)
            {
                await AdminResponse.ErrorAsync(context, error);
                return null;
            }

            if (selected.Value?[NameField] is not JsonValue name || !name.TryGetValue<string>(out var pluginName))
            {
                await AdminResponse.NotFoundAsync(context);
                return null;
            }

            body = WithName(body, pluginName);
        }

        return await WriteArguments.ToRequestOrRespondAsync(context, body, plugins);
    }

    private static bool HasName(RequestBody body) => body.Kind switch
    {
        RequestBodyKind.Json => body.Json is not JsonObject json || json.ContainsKey(NameField),
        RequestBodyKind.Form => body.Fields.Exists(static field => field.Key == NameField),
        _ => false,
    };

    private static RequestBody WithName(RequestBody body, string name)
    {
        if (body.Kind == RequestBodyKind.Json)
        {
            ((JsonObject)body.Json!)[NameField] = name;
            return body;
        }

        if (body.Kind == RequestBodyKind.Form)
        {
            return body with { Fields = [.. body.Fields, new(NameField, name)] };
        }

        return body with { Kind = RequestBodyKind.Json, Json = new JsonObject { [NameField] = name } };
    }
}
