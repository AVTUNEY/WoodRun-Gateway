using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Node;
using WoodRun.Declarative.Errors;
using WoodRun.Declarative.Export;
using WoodRun.Declarative.Loading;

namespace WoodRun.Admin.Configuration;

internal sealed class ConfigEndpoint(GatewayNode node)
{
    private const string ExpectedConfiguration = "expected a declarative configuration";
    private const string CannotParseJson = "Cannot parse JSON body";
    private const string OnlyWithoutDatabase = "this endpoint is only available when WoodRun is configured to not use a database";

    private readonly ConfigApplier _applier = new(node);

    public Task HandleAsync(HttpContext context) => new MethodTable()
        .On(HttpMethods.Get, http => node.Database is null ? GetAsync(http) : DatabaseOnlyAsync(http))
        .On(HttpMethods.Post, http => node.Database is null ? PostAsync(http) : DatabaseOnlyAsync(http))
        .DispatchAsync(context);

    private static Task DatabaseOnlyAsync(HttpContext context) =>
        AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, OnlyWithoutDatabase);

    private Task GetAsync(HttpContext context)
    {
        var exporter = new DeclarativeExporter(node.Loader.Entities, node.Loader.KnownEntities);
        var yaml = DeclarativeExporter.ToYaml(exporter.Export(node.Snapshots.Current, ExportOptions.File));
        return AdminResponse.JsonAsync(context, StatusCodes.Status200OK, new JsonObject { [ConfigParameters.Config] = yaml });
    }

    private async Task PostAsync(HttpContext context)
    {
        var body = await RequestBody.ReadAsync(context);
        if (body.Kind == RequestBodyKind.InvalidJson)
        {
            await AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, CannotParseJson);
            return;
        }

        var parameters = ConfigParameters.Merge(context, body);
        var flattenErrors = ConfigParameters.IsTruthy(parameters[ConfigParameters.FlattenErrors]);
        var checkHash = ConfigParameters.IsCheckHash(parameters[ConfigParameters.CheckHash]);
        parameters.Remove(ConfigParameters.FlattenErrors);
        parameters.Remove(ConfigParameters.CheckHash);
        var oldHash = node.Snapshots.Current.ConfigurationHash;

        var (table, hash, failure) = Hydrate(parameters, body);
        if (failure is not null)
        {
            await AdminResponse.JsonAsync(context, StatusCodes.Status400BadRequest, failure);
            return;
        }

        if (checkHash && hash is not null && hash == oldHash)
        {
            await AdminResponse.EmptyAsync(context, StatusCodes.Status304NotModified);
            return;
        }

        var result = _applier.Apply(table!, hash, flattenErrors);
        var status = result.IsLoaded ? StatusCodes.Status201Created : StatusCodes.Status400BadRequest;
        await AdminResponse.JsonAsync(context, status, result.Body);
    }

    private static (JsonObject? Table, string? Hash, JsonObject? Failure) Hydrate(JsonObject parameters, RequestBody body)
    {
        if (parameters.ContainsKey(ConfigParameters.FormatVersion))
        {
            return (parameters, null, null);
        }

        var text = parameters[ConfigParameters.Config] is { } config ? ConfigParameters.LuaText(config) : body.Text;
        if (string.IsNullOrEmpty(text))
        {
            return (null, null, new JsonObject { ["message"] = ExpectedConfiguration });
        }

        var unserialized = DeclarativeConfigLoader.Unserialize(text);
        return unserialized.IsValid
            ? (unserialized.Config, unserialized.Hash, null)
            : (null, null, DeclarativeError.ParseFailure(unserialized.Error!).ToJson());
    }
}
