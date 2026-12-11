using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class CertificateKeys(EntityResponder responder, EntityCatalog catalog)
{
    private const string SniNotFound = "SNI not found";
    private const string CertificateField = "certificate";
    private const string SnisField = "snis";

    public async Task<(string? Id, string? SniName)> ResolveOrRespondAsync(HttpContext context, string key)
    {
        if (EntityLookup.IsValidUuid(key))
        {
            return (key, null);
        }

        var selected = await responder.Store.SelectAsync(catalog.Get(EntityCatalog.Snis), EntityKey.FromPath(key), context.RequestAborted);
        if (selected.Error is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return (null, null);
        }

        if (EntityResponder.IdOf(selected.Value?[CertificateField] as JsonObject) is { } certificateId)
        {
            return (certificateId, key);
        }

        if (!HttpMethods.IsPut(context.Request.Method))
        {
            await AdminResponse.MessageAsync(context, StatusCodes.Status404NotFound, SniNotFound);
            return (null, null);
        }

        return (Guid.NewGuid().ToString(), key);
    }

    public static void PrepareSnis(WriteRequest request, string? sniName, bool isPut)
    {
        var values = request.Values;
        var present = values.TryGetPropertyValue(SnisField, out var snis);
        switch (snis)
        {
            case JsonArray list when sniName is not null && isPut && !list.Any(item => item?.ToString() == sniName):
                list.Add((JsonNode?)JsonValue.Create(sniName));
                break;
            case JsonValue value when value.TryGetValue<string>(out var single):
                values[SnisField] = sniName is not null && isPut && sniName != single ? new JsonArray(single, sniName) : new JsonArray(single);
                break;
            case null when !present && isPut:
                values[SnisField] = null;
                break;
        }
    }
}
