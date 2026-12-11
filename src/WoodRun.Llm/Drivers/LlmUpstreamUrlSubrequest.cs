using System.Globalization;
using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers;

internal static class LlmUpstreamUrlSubrequest
{
    private const string JsonContentType = "application/json";
    private const string MissingUrl = "request to ai service failed: missing upstream_url";
    private const int LastSuccessStatus = 299;

    public static ValueTask<LlmSubrequestResult> SendAsync(LlmHttp http, LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Config.Model.Options?.UpstreamUrl is { } url
            ? SendAsync(http, url, request, cancellationToken)
            : ValueTask.FromResult(new LlmSubrequestResult(null, 0, MissingUrl));
    }

    public static async ValueTask<LlmSubrequestResult> SendAsync(LlmHttp http, string url, LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(request);
        var response = await http.SendAsync(url, request.Body, LlmUpstreamUrls.PostMethod, Headers(request), request.Http, cancellationToken);
        if (response.Error is { } error)
        {
            return new LlmSubrequestResult(null, 0, "request to ai service failed: " + error);
        }

        return response.Status > LastSuccessStatus
            ? new LlmSubrequestResult(response.Body, response.Status, "status code " + response.Status.ToString(CultureInfo.InvariantCulture))
            : new LlmSubrequestResult(response.Body, response.Status, null);
    }

    public static List<KeyValuePair<string, string>> Headers(LlmSubrequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var headers = new List<KeyValuePair<string, string>> { new("Accept", JsonContentType), new("Content-Type", JsonContentType) };
        if (request.Config.Auth is { HeaderName: { } name } auth)
        {
            headers.Add(new(name, auth.HeaderValue ?? ""));
        }

        return headers;
    }
}
