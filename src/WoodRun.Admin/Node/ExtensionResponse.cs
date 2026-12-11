using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Http;

namespace WoodRun.Admin.Node;

public static class ExtensionResponse
{
    public static Task JsonAsync(HttpContext context, int status, JsonNode body) => AdminResponse.JsonAsync(context, status, body);

    public static Task EmptyAsync(HttpContext context, int status) => AdminResponse.EmptyAsync(context, status);

    public static Task UnexpectedAsync(HttpContext context) => AdminResponse.UnexpectedAsync(context);

    public static Task ErrorPageAsync(HttpContext context, int status) =>
        AdminResponse.NginxPageAsync(context, status, Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status));
}
