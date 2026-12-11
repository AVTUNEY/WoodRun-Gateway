using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;
using WoodRun.Data.Postgres.Strategy;

namespace WoodRun.Admin.Entities;

internal sealed class EntityResponder(IEntityStore store)
{
    public IEntityStore Store { get; } = store;

    public async Task<JsonObject?> SelectOrRespondAsync(HttpContext context, AdminEntity entity, EntityKey key)
    {
        var result = await Store.SelectAsync(entity, key, context.RequestAborted);
        return await ValueOrRespondAsync(context, result);
    }

    public static async Task<JsonObject?> ValueOrRespondAsync(HttpContext context, DataResult<JsonObject> result)
    {
        if (result.Error is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return null;
        }

        if (result.Value is null)
        {
            await AdminResponse.NotFoundAsync(context);
        }

        return result.Value;
    }

    public static async Task RespondAsync(HttpContext context, DataResult<JsonObject> result, int status)
    {
        if (await ValueOrRespondAsync(context, result) is { } entity)
        {
            await AdminResponse.JsonAsync(context, status, entity);
        }
    }

    public static Task RespondDeletedAsync(HttpContext context, DataResult<bool> result) =>
        result.Error is { } error
            ? AdminResponse.ErrorAsync(context, error)
            : AdminResponse.EmptyAsync(context, StatusCodes.Status204NoContent);

    public static JsonObject? ForeignKeyOf(JsonObject entity, string field) => entity[field] as JsonObject;

    public static string? IdOf(JsonObject? entity) =>
        entity?[AdminEntity.IdField] is JsonValue value && value.TryGetValue<string>(out var id) ? id : null;

    public static JsonObject PrimaryKeyOf(JsonObject entity) => new() { [AdminEntity.IdField] = IdOf(entity) };

    public static bool BelongsTo(JsonObject child, string field, JsonObject parent) =>
        IdOf(ForeignKeyOf(child, field)) is { } id && id == IdOf(parent);
}
