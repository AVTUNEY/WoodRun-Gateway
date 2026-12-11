using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Http;
using WoodRun.Admin.Paging;

namespace WoodRun.Admin.Entities;

internal sealed class TagHandlers(EntityResponder responder)
{
    public const string EntityName = "tags";

    public async Task GetAsync(HttpContext context, AdminEntity tags, string tag, string rawTag)
    {
        var arguments = RequestArguments.Uri(context, tags.Schema);
        var (query, error) = PageQuery.Parse(arguments, tags, checkSizeRange: false);
        var page = error is null ? await responder.Store.PageByTagAsync(tag, query!, context.RequestAborted) : default;
        if ((error ?? page.Error) is { } failure)
        {
            await AdminResponse.ErrorAsync(context, failure);
            return;
        }

        var offset = page.Value!.Offset;
        var next = offset is null ? null : $"/{EntityName}/{rawTag}?offset={UriEscaping.Escape(offset)}";
        await AdminResponse.JsonAsync(context, StatusCodes.Status200OK, PageBody.Create(page.Value.Rows, offset, next));
    }
}
