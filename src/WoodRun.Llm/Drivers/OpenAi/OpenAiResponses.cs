using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.OpenAi;

internal static class OpenAiResponses
{
    public static LlmResult<string> Check(string response, string provider, string routeType)
    {
        if (routeType is not (LlmRouteTypes.Chat or LlmRouteTypes.Completions))
        {
            return LlmResults.Fail<string>(string.Concat("no transformer available from format ", provider, "://", routeType));
        }

        var error = HasChoices(response, routeType);
        return error is null
            ? LlmResults.Ok<string>(response)
            : LlmResults.Fail<string>(string.Concat("transformation failed from type ", provider, "://", routeType, ": ", error));
    }

    private static string? HasChoices(string response, string routeType)
    {
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(response);
        }
        catch (JsonException)
        {
            return string.Concat("failed to decode ", routeType, " response");
        }

        return LuaJson.IsTruthy(parsed as JsonObject, "choices") ? null : string.Concat("'choices' not in ", routeType, " response");
    }
}
