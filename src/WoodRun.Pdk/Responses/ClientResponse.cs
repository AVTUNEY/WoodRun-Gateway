using System.Text.Json.Nodes;
using Microsoft.Extensions.Primitives;
using WoodRun.Core.Lua;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Responses;

public readonly struct ClientResponse(PluginContext context)
{
    private const int MinimumStatus = 100;
    private const int MinimumErrorStatus = 400;
    private const int MaximumStatus = 599;

    public string Source => context.ResponseSource;

    public int Status
    {
        get => context.Http.Response.StatusCode;
        set => context.Http.Response.StatusCode = value;
    }

    public string? GetHeader(string name) =>
        context.Http.Response.Headers.TryGetValue(name, out var values) && values.Count > 0 ? values[0] : null;

    public void SetHeader(string name, string value) => context.Http.Response.Headers[name] = value;

    public string? GetTrailer(string name)
    {
        if (context.UpstreamTrailers is not { } trailers || !trailers.NonValidated.TryGetValues(name, out var values))
        {
            return null;
        }

        foreach (var value in values)
        {
            return value;
        }

        return null;
    }

    public void AddHeader(string name, string value)
    {
        var headers = context.Http.Response.Headers;
        headers[name] = StringValues.Concat(headers[name], value);
    }

    public void ClearHeader(string name) => context.Http.Response.Headers.Remove(name);

    public void Exit(int status, string? body = null, IReadOnlyList<KeyValuePair<string, string>>? headers = null)
    {
        if (body is null && context.Phase == PluginPhase.HeaderFilter)
        {
            ExitFromHeaderFilter(status, headers ?? []);
            return;
        }

        Record(status, MinimumStatus, new PluginExit(status, body, headers ?? [], PluginExitKind.Text));
    }

    public void ExitRaw(int status, byte[] body, IReadOnlyList<KeyValuePair<string, string>>? headers = null) =>
        Record(status, MinimumStatus, new PluginExit(status, null, headers ?? [], PluginExitKind.Text) { RawBody = body });

    public void ExitJson(int status, JsonNode body, IReadOnlyList<KeyValuePair<string, string>>? headers = null) =>
        Record(status, MinimumStatus, new PluginExit(status, CjsonText.Encode(body, escapeForwardSlash: false), headers ?? [], PluginExitKind.Json));

    public void ExitFromCache(int status, byte[] body, IReadOnlyList<KeyValuePair<string, string>> headers)
    {
        Record(status, MinimumStatus, new PluginExit(status, null, headers, PluginExitKind.Cached) { RawBody = body });
        context.Proxied = true;
    }

    public void Error(int status, string? message = null, IReadOnlyList<KeyValuePair<string, string>>? headers = null) =>
        Record(status, MinimumErrorStatus, new PluginExit(status, message, headers ?? [], PluginExitKind.Error));

    private void ExitFromHeaderFilter(int status, IReadOnlyList<KeyValuePair<string, string>> headers)
    {
        CheckStatus(status, MinimumStatus);
        var response = context.Http.Response;
        response.StatusCode = status;
        foreach (var (name, value) in headers)
        {
            response.Headers[name] = value;
        }

        response.ContentLength = 0;
        context.Exited = true;
        context.HeaderFilterExited = true;
    }

    private static void CheckStatus(int status, int minimum)
    {
        if (status < minimum || status > MaximumStatus)
        {
            throw new ArgumentOutOfRangeException(nameof(status), status, $"code must be a number between {minimum} and {MaximumStatus}");
        }
    }

    private void Record(int status, int minimum, PluginExit exit)
    {
        CheckStatus(status, minimum);

        if (context.Phase is not (PluginPhase.Rewrite or PluginPhase.Access))
        {
            throw new InvalidOperationException("a response can only be ended in the rewrite or access phase");
        }

        context.Exited = true;
        context.Exit ??= exit;
    }
}
