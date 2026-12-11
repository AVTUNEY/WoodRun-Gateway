using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.Tests.AiPromptGuard;

internal sealed class AiPromptGuardUnitRequest
{
    private static readonly Dictionary<string, string> _fixtures = new(StringComparer.Ordinal)
    {
        ["user"] = "this is a user request",
        ["system"] = "this is a system message",
        ["assistant"] = "this is an assistant reply",
    };

    private readonly JsonArray _messages = [new JsonObject { ["role"] = "system", ["content"] = _fixtures["system"] }];

    public JsonObject Body => new() { ["messages"] = _messages.DeepClone() };

    public AiPromptGuardUnitRequest Append(string role, string custom)
    {
        var content = string.Concat(_fixtures[role], " with custom content ", custom);
        _messages.Add((JsonNode)new JsonObject { ["role"] = "user", ["content"] = content });
        return this;
    }
}
