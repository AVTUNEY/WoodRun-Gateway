using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Arguments;
using WoodRun.Admin.Configuration;
using WoodRun.Admin.Http;

namespace WoodRun.Admin.Node;

public static class ExtensionRequest
{
    private const string CannotParseJson = "Cannot parse JSON body";

    public static async Task<JsonObject?> ParametersAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var body = await RequestBody.ReadAsync(context);
        return body.Kind == RequestBodyKind.InvalidJson ? null : ConfigParameters.Merge(context, body);
    }

    public static Task InvalidJsonAsync(HttpContext context) =>
        AdminResponse.MessageAsync(context, StatusCodes.Status400BadRequest, CannotParseJson);
}
