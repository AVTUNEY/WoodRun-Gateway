using System.Text.Json.Nodes;

namespace WoodRun.Llm.Filters;

public static class AiExit
{
    private const int BadRequest = 400;

    public static void Bail(AiFilterContext context, int status, string? message = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (message is null)
        {
            context.Plugin.Response.Exit(status);
            return;
        }

        if (status == BadRequest)
        {
            AiLog.BadRequest(context.Services.Logger, message);
        }

        context.Plugin.Response.ExitJson(status, ErrorBody(message));
    }

    public static JsonObject ErrorBody(string message) => new() { ["error"] = new JsonObject { ["message"] = message } };
}
