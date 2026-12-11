using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;
using WoodRun.Llm.SharedFilters;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Ai.AiPromptTemplate;

internal sealed class RenderPromptTemplateFilter(AiPromptTemplateConfig template) : IAiRequestFilter
{
    public const string FilterName = "render-prompt-template";
    public const string OriginalRequestKey = "ai.payload.original_request";

    private const int BadRequest = 400;
    private const string ReferencePrefix = "{template://";
    private const string NotJson = "this LLM route only supports application/json requests";
    private const string BothFormats = "cannot run 'messages' and 'prompt' templates at the same time";
    private const string NoFormat = "only 'llm/v1/chat' and 'llm/v1/completions' formats are supported for templating";
    private const string Untemplated = "this LLM route only supports templated requests";

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestTransformation;

    public async ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var raw = await AiRequestBodies.GetRawBodyAsync(context.Plugin, template.MaxRequestBodySize);
        if (template.LogOriginalRequest)
        {
            context.Plugin.SetSerializeValue(OriginalRequestKey, raw is null ? null : JsonValue.Create(Encoding.UTF8.GetString(raw)));
        }

        var body = raw is null ? null : await AiRequestBodies.ReadAsync(RequestBodyReader.Json, raw, template.MaxRequestBodySize);
        if (body?.Value is not (JsonObject or JsonArray))
        {
            return Bail(context, NotJson);
        }

        var request = body.Value as JsonObject ?? [];
        var hasMessages = LuaJson.IsTruthy(request, "messages");
        var hasPrompt = LuaJson.IsTruthy(request, "prompt");
        if (hasMessages && hasPrompt)
        {
            return Bail(context, BothFormats);
        }

        if (!hasMessages && !hasPrompt)
        {
            return Bail(context, NoFormat);
        }

        var reference = LuaJson.AsString(request[hasMessages ? "messages" : "prompt"]);
        if (TemplateName(reference) is not { } name)
        {
            return template.AllowUntemplatedRequests ? AiFilterResult.Ok : Bail(context, Untemplated);
        }

        return Render(context, request, name);
    }

    private AiFilterResult Render(AiFilterContext context, JsonObject request, string name)
    {
        var found = Find(name);
        if (found is null)
        {
            return Bail(context, string.Concat("could not find template name [", name, "]"));
        }

        var properties = LuaJson.IsTruthy(request, "properties") ? request["properties"] : new JsonObject();
        var rendered = AiPromptTemplateRenderer.Render(found, properties);
        if (!rendered.IsSuccess)
        {
            return Bail(context, rendered.Error!);
        }

        context.Plugin.ServiceRequest.SetRawBody(Encoding.UTF8.GetBytes(rendered.Value!));
        return AiFilterResult.Ok;
    }

    public static string? TemplateName(string? reference) =>
        reference is not null && reference.StartsWith(ReferencePrefix, StringComparison.Ordinal) && reference.EndsWith('}')
            ? reference[ReferencePrefix.Length..^1]
            : null;

    private AiPromptTemplateEntry? Find(string name)
    {
        foreach (var entry in template.Templates)
        {
            if (entry.Name == name)
            {
                return entry;
            }
        }

        return null;
    }

    private static AiFilterResult Bail(AiFilterContext context, string message)
    {
        AiExit.Bail(context, BadRequest, message);
        return AiFilterResult.Ok;
    }
}
