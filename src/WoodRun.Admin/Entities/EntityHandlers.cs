using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Stores;

namespace WoodRun.Admin.Entities;

internal sealed class EntityHandlers(EntityResponder responder)
{
    public async Task GetAsync(HttpContext context, AdminEntity entity, string key)
    {
        if (await EntityResponder.ValueOrRespondAsync(context, await responder.Store.SelectForDisplayAsync(entity, EntityKey.FromPath(key), context.RequestAborted)) is { } found)
        {
            await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, found);
        }
    }

    public async Task PutAsync(HttpContext context, AdminEntity entity, string key, Action<WriteRequest>? prepare = null)
    {
        if (await WriteArguments.ReadOrRespondAsync(context, entity) is { } request)
        {
            prepare?.Invoke(request);
            var result = await responder.Store.UpsertAsync(entity, EntityKey.FromPath(key), request, context.RequestAborted);
            await EntityResponder.RespondAsync(context, result, StatusCodes.Status200OK);
        }
    }

    public async Task PatchAsync(HttpContext context, AdminEntity entity, string key, Action<WriteRequest>? prepare = null, Func<HttpContext, Task<WriteRequest?>>? read = null)
    {
        if (await (read ?? (http => WriteArguments.ReadOrRespondAsync(http, entity)))(context) is { } request)
        {
            prepare?.Invoke(request);
            var result = await responder.Store.UpdateAsync(entity, EntityKey.FromPath(key), request, context.RequestAborted);
            await EntityResponder.RespondAsync(context, result, StatusCodes.Status200OK);
        }
    }

    public async Task DeleteAsync(HttpContext context, AdminEntity entity, string key) =>
        await EntityResponder.RespondDeletedAsync(context, await responder.Store.DeleteAsync(entity, EntityKey.FromPath(key), context.RequestAborted));
}
