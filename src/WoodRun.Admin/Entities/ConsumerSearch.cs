using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;

namespace WoodRun.Admin.Entities;

internal sealed class ConsumerSearch(EntityResponder responder, CollectionHandlers collections)
{
    private const string CustomIdField = "custom_id";
    private const string InvalidCustomId = "custom_id must be an unempty string";

    public async Task GetAsync(HttpContext context, AdminEntity consumers)
    {
        var argument = RequestArguments.Uri(context, consumers.Schema)[CustomIdField];
        if (argument is null)
        {
            await collections.GetAsync(context, consumers);
            return;
        }

        if (argument is not string { Length: > 0 } customId)
        {
            await AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, InvalidCustomId);
            return;
        }

        var result = await responder.Store.SelectByFieldAsync(consumers, CustomIdField, customId, context.RequestAborted);
        if (result.Error is { } error)
        {
            await AdminResponse.ErrorAsync(context, error);
            return;
        }

        var data = result.Value is { } consumer ? new JsonArray(consumer) : [];
        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, new JsonObject { ["data"] = data, ["next"] = null });
    }
}
