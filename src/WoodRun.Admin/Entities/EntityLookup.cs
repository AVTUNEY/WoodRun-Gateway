using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Schema.Errors;

namespace WoodRun.Admin.Entities;

internal static partial class EntityLookup
{
    private const int UuidLength = 36;

    public static bool IsValidUuid(string text) => text.Length == UuidLength && UuidPattern().IsMatch(text);

    public static LookupResult Select(EntityReader reader, AdminEntity entity, string key)
    {
        if (IsValidUuid(key))
        {
            return new LookupResult(reader.FindById(entity, key), null);
        }

        if (entity.EndpointKey is { } endpointKey)
        {
            return ValidateUnique(entity, endpointKey, key) is { } error
                ? new LookupResult(null, error)
                : new LookupResult(reader.FindByEndpointKey(entity, key), null);
        }

        return new LookupResult(null, InvalidPrimaryKey(entity, key));
    }

    public static DaoError? ValidateUnique(AdminEntity entity, string field, string value)
    {
        var result = entity.Schema.Validate(new JsonObject { [field] = value }, fullCheck: false);
        return result.Errors?.GetMessage(field) is { } message ? DaoError.InvalidUnique(field, message) : null;
    }

    public static DaoError InvalidPrimaryKey(AdminEntity entity, string key)
    {
        var result = entity.Schema.ValidatePrimaryKey(new JsonObject { [AdminEntity.IdField] = key });
        var errors = result.Errors?.ToJson() as JsonObject ?? [];
        return DaoError.InvalidPrimaryKey(errors);
    }

    public static JsonObject PrimaryKeyOf(JsonElement row) => new() { [AdminEntity.IdField] = EntityReader.IdOf(row) };

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.IgnoreCase)]
    private static partial Regex UuidPattern();
}
