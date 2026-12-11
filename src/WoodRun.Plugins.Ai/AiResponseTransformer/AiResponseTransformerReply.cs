using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Client;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal static class AiResponseTransformerReply
{
    private const int MinimumStatus = 100;
    private const int MaximumStatus = 599;
    private const string BadInstructions = "failed to parse JSON response instructions from AI backend: ";
    private const string BadStatus = "code must be a number between 100 and 599";
    private const string BadBody = "body must be a nil, string or table";

    public static AiFilterResult Send(AiFilterContext context, string body, List<KeyValuePair<string, string>> headers, int status, string source)
    {
        ArgumentNullException.ThrowIfNull(context);
        MarkSent(context, source);
        context.Plugin.Response.Exit(status, body, headers);
        return AiFilterResult.Ok;
    }

    public static AiFilterResult SendInstructions(AiFilterContext context, string transformed, List<KeyValuePair<string, string>> headers, string source)
    {
        ArgumentNullException.ThrowIfNull(context);
        var parsed = LlmClient.ParseJsonInstructions(transformed);
        if (!parsed.IsSuccess)
        {
            AiTransformerCalls.InternalServerError(context, BadInstructions + parsed.Error);
            return AiFilterResult.Ok;
        }

        var instructions = parsed.Value!;
        AiResponseTransformerHeaders.Override(headers, instructions.Headers);
        if (Status(instructions.Status) is not { } status)
        {
            return AiFilterResult.Fail(BadStatus);
        }

        switch (instructions.Body)
        {
            case JsonValue text when text.GetValueKind() == JsonValueKind.String:
                MarkSent(context, source);
                context.Plugin.Response.Exit(status, text.GetValue<string>(), headers);
                return AiFilterResult.Ok;
            case JsonObject or JsonArray:
                MarkSent(context, source);
                context.Plugin.Response.ExitJson(status, instructions.Body, headers);
                return AiFilterResult.Ok;
            default:
                return AiFilterResult.Fail(BadBody);
        }
    }

    private static int? Status(JsonNode status) =>
        LuaJson.AsNumber(status) is { } number && number >= MinimumStatus && number <= MaximumStatus ? (int)number : null;

    private static void MarkSent(AiFilterContext context, string source)
    {
        context.State.ResponseTransformed = true;
        context.State.MarkResponseBodySent(source);
    }
}
