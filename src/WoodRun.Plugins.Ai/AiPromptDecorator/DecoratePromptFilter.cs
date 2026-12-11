using System.Text.Json.Nodes;
using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal sealed class DecoratePromptFilter(AiPromptDecoratorPrompts prompts) : IAiRequestFilter
{
    public const string FilterName = "decorate-prompt";

    private const int BadRequest = 400;
    private const string JsonContentType = "application/json";
    private const string NotChat = "this LLM route only supports llm/chat type requests";
    private const string NotIterable = "attempt to iterate over the 'messages' of the request";

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestTransformation;

    public ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var request = context.State.RequestBody ?? [];
        var shape = AiPromptDecoratorMessages.Classify(request);
        if (shape == AiPromptDecoratorMessageShape.Empty)
        {
            AiExit.Bail(context, BadRequest, NotChat);
            return ValueTask.FromResult(AiFilterResult.Ok);
        }

        if (shape == AiPromptDecoratorMessageShape.NotIterable)
        {
            return ValueTask.FromResult(AiFilterResult.Fail(NotIterable));
        }

        var decorated = Execute((JsonObject)request.DeepClone(), prompts);
        context.Plugin.ServiceRequest.SetBody(decorated, JsonContentType);
        context.State.SetRequestBody(decorated, FilterName);
        return ValueTask.FromResult(AiFilterResult.Ok);
    }

    public static JsonObject Execute(JsonObject request, AiPromptDecoratorPrompts prompts)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(prompts);
        var messages = new JsonArray();
        AddAll(messages, prompts.Prepend);
        if (request["messages"] is JsonArray old)
        {
            foreach (var message in old)
            {
                messages.Add(message?.DeepClone());
            }
        }

        AddAll(messages, prompts.Append);
        request["messages"] = messages;
        return request;
    }

    private static void AddAll(JsonArray messages, IReadOnlyList<AiPromptDecoratorMessage>? prompts)
    {
        foreach (var prompt in prompts ?? [])
        {
            messages.Add((JsonNode)new JsonObject { ["role"] = prompt.Role, ["content"] = prompt.Content });
        }
    }
}
