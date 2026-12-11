using System.Globalization;
using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers.OpenAi;

internal sealed class OpenAiSubrequest(LlmHttp http, string provider, IReadOnlyList<KeyValuePair<string, string>>? extraHeaders = null)
{
    private const string JsonContentType = "application/json";
    private const int LastSuccessStatus = 299;

    public async ValueTask<LlmSubrequestResult> SendAsync(LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var operation = LlmUpstreamUrls.Operation(provider, request.Config.RouteType);
        var url = request.Config.Model.Options?.UpstreamUrl ?? string.Concat(LlmUpstreamUrls.Format(provider), operation?.Path);
        var headers = new List<KeyValuePair<string, string>> { new("Accept", JsonContentType), new("Content-Type", JsonContentType) };
        headers.AddRange(extraHeaders ?? []);
        if (request.Config.Auth is { HeaderName: { } name } auth)
        {
            headers.Add(new(name, auth.HeaderValue ?? ""));
        }

        var response = await http.SendAsync(url, request.Body, operation?.Method ?? LlmUpstreamUrls.PostMethod, headers, request.Http, cancellationToken);
        if (response.Error is { } error)
        {
            return new LlmSubrequestResult(null, 0, "request to ai service failed: " + error);
        }

        return response.Status > LastSuccessStatus
            ? new LlmSubrequestResult(response.Body, response.Status, "status code " + response.Status.ToString(CultureInfo.InvariantCulture))
            : new LlmSubrequestResult(response.Body, response.Status, null);
    }
}
