using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal static class AiPromptDecoratorMessages
{
    public static AiPromptDecoratorMessageShape Classify(JsonObject request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!request.TryGetPropertyValue("messages", out var messages))
        {
            return AiPromptDecoratorMessageShape.Empty;
        }

        return messages switch
        {
            JsonArray { Count: > 0 } => AiPromptDecoratorMessageShape.Messages,
            JsonArray or JsonObject => AiPromptDecoratorMessageShape.Empty,
            JsonValue value when value.GetValueKind() == JsonValueKind.False => AiPromptDecoratorMessageShape.Empty,
            JsonValue value when value.GetValueKind() == JsonValueKind.String && value.GetValue<string>().Length == 0 => AiPromptDecoratorMessageShape.Empty,
            _ => AiPromptDecoratorMessageShape.NotIterable,
        };
    }
}
