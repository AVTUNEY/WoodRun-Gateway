using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Admin.Node;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Host.Hosting;

internal static class AcmeEndpoints
{
    private const string AcmePath = "/acme";
    private const string CertificatesPath = "/acme/certificates";
    private const string CertificatePath = "/acme/certificates/:certificates";
    private const string CertificateParameter = "certificates";

    public static void Register(GatewayNode node, AcmeAdmin admin)
    {
        Add(node, HttpMethods.Post, AcmePath, context => WithParametersAsync(context, parameters => admin.CreateAsync(node.Snapshots.Current, parameters)));
        Add(node, HttpMethods.Patch, AcmePath, _ => Task.FromResult(admin.Renew()));
        Add(node, HttpMethods.Get, CertificatesPath, context => WithParametersAsync(context, parameters => admin.ListAsync(node.Snapshots.Current, parameters)));
        Add(node, HttpMethods.Get, CertificatePath, context => admin.FindAsync(node.Snapshots.Current, context.Request.RouteValues[CertificateParameter] as string ?? ""));
    }

    private static void Add(GatewayNode node, string method, string path, Func<HttpContext, Task<AcmeAdminResult?>> handle) =>
        node.Extensions.Add(new ExtensionEndpoint(method, path, async context => await WriteAsync(context, await handle(context)), OnAdmin: true, OnStatus: false));

    private static void Add(GatewayNode node, string method, string path, Func<HttpContext, Task<AcmeAdminResult>> handle) =>
        Add(node, method, path, async context => (AcmeAdminResult?)await handle(context));

    private static async Task<AcmeAdminResult?> WithParametersAsync(HttpContext context, Func<JsonObject, Task<AcmeAdminResult>> handle) =>
        await ExtensionRequest.ParametersAsync(context) is { } parameters ? await handle(parameters) : null;

    private static Task WriteAsync(HttpContext context, AcmeAdminResult? result) => result switch
    {
        null => ExtensionRequest.InvalidJsonAsync(context),
        { Body: { } body } => ExtensionResponse.JsonAsync(context, result.Value.Status, body),
        { Status: StatusCodes.Status500InternalServerError } => ExtensionResponse.UnexpectedAsync(context),
        { Status: >= StatusCodes.Status400BadRequest } => ExtensionResponse.ErrorPageAsync(context, result.Value.Status),
        _ => ExtensionResponse.EmptyAsync(context, result.Value.Status),
    };
}
