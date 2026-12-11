using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;
using WoodRun.Schema;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Export;

namespace WoodRun.Admin.Schemas;

internal sealed class SchemaEndpoints(GatewayNode node)
{
    private const string PluginsEntity = "plugins";
    private const string VaultsEntity = "vaults";
    private const string ValidateSegment = "validate";
    private const string ConfigField = "config";
    private const string ValidationSucceeded = "schema validation successful";

    private readonly IReadOnlyList<string> _entities = GatewayNode.DatabaseEntities(node.Loader);

    public Task HandleAsync(HttpContext context, string[] segments) => segments switch
    {
        [_, PluginsEntity, ValidateSegment] => Post(context, http => ValidateAsync(http, PluginsEntity)),
        [_, VaultsEntity, ValidateSegment] => Post(context, http => ValidateAsync(http, VaultsEntity)),
        [_, var entity, ValidateSegment] => Post(context, http => ValidateAsync(http, Uri.UnescapeDataString(entity))),
        [_, PluginsEntity, var name] => Get(context, http => SubschemaAsync(http, PluginsEntity, Uri.UnescapeDataString(name), "plugin")),
        [_, VaultsEntity, var name] => Get(context, http => SubschemaAsync(http, VaultsEntity, Uri.UnescapeDataString(name), "vault")),
        [_, "filters", var name] => Get(context, http => AdminResponse.MessageAsync(http, StatusCodes.Status404NotFound, $"Filter '{Uri.UnescapeDataString(name)}' not found")),
        [_, var entity] => Get(context, http => EntityAsync(http, Uri.UnescapeDataString(entity))),
        _ => AdminResponse.NotFoundAsync(context),
    };

    public Task PluginConfigAsync(HttpContext context, string name) => Get(context, http =>
    {
        if (Subschema(PluginsEntity, name)?.Definition.Fields.FirstOrDefault(static field => field.Name == ConfigField) is not { Fields: { } fields } config)
        {
            return AdminResponse.MessageAsync(http, StatusCodes.Status404NotFound, $"No plugin named '{name}'");
        }

        var body = new JsonObject { ["fields"] = SchemaJson.RenderFields(fields), ["entity_checks"] = SchemaJson.RenderChecks(config.EntityChecks) };
        return AdminResponse.JsonAsync(http, StatusCodes.Status200OK, body);
    });

    private Task EntityAsync(HttpContext context, string name) => Entity(name) is { } schema
        ? AdminResponse.JsonAsync(context, StatusCodes.Status200OK, SchemaJson.Render(schema.Definition))
        : AdminResponse.MessageAsync(context, StatusCodes.Status404NotFound, $"No entity named '{name}'");

    private Task SubschemaAsync(HttpContext context, string entity, string name, string kind) => Subschema(entity, name) is { } schema
        ? AdminResponse.JsonAsync(context, StatusCodes.Status200OK, SchemaJson.Render(schema.Definition))
        : AdminResponse.MessageAsync(context, StatusCodes.Status404NotFound, $"No {kind} named '{name}'");

    private async Task ValidateAsync(HttpContext context, string name)
    {
        if (Entity(name) is not { } schema)
        {
            await AdminResponse.MessageAsync(context, StatusCodes.Status404NotFound, $"No entity named '{name}'");
            return;
        }

        if (await ValidationParameters.ReadOrRespondAsync(context) is not { } parameters)
        {
            return;
        }

        var processed = schema.ProcessAutoFields(parameters, ProcessContext.Insert);
        var errors = processed.Errors ?? schema.Validate(processed.Data!).Errors;
        if (errors is not null)
        {
            await AdminResponse.JsonAsync(context, StatusCodes.Status400BadRequest, DaoError.SchemaViolation(errors).ToJson());
            return;
        }

        await AdminResponse.MessageAsync(context, StatusCodes.Status200OK, ValidationSucceeded);
    }

    private EntitySchema? Entity(string name) => _entities.Contains(name, StringComparer.Ordinal) ? node.Loader.Entities.Get(name) : null;

    private EntitySchema? Subschema(string entity, string name) => Entity(entity)?.Subschemas.GetValueOrDefault(name);

    private static Task Get(HttpContext context, Func<HttpContext, Task> handler) =>
        new MethodTable().On(HttpMethods.Get, handler).DispatchAsync(context);

    private static Task Post(HttpContext context, Func<HttpContext, Task> handler) =>
        new MethodTable().On(HttpMethods.Post, handler).DispatchAsync(context);
}
