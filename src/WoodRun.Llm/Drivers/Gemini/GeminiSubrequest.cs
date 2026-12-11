using System.Globalization;
using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers.Gemini;

internal sealed class GeminiSubrequest(LlmHttp http)
{
    private const string JsonContentType = "application/json";
    private const int LastSuccessStatus = 299;
    private const string UnsupportedRoute = "no gemini operation for route type ";

    public async ValueTask<LlmSubrequestResult> SendAsync(LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var url = GeminiUpstream.Url(request.Config, request.Config.Model, GeminiUpstream.GenerateContent);
        if (url is null || GeminiUpstream.Method(request.Config) is not { } method)
        {
            return new LlmSubrequestResult(null, 0, UnsupportedRoute + request.Config.RouteType);
        }

        var headers = new List<KeyValuePair<string, string>> { new("Accept", JsonContentType), new("Content-Type", JsonContentType) };
        if (request.Identity is GeminiIdentity identity)
        {
            var token = await identity.TokenAsync(cancellationToken);
            if (!token.IsSuccess)
            {
                return new LlmSubrequestResult(null, 0, token.Error);
            }

            headers.Add(new("Authorization", "Bearer " + token.Value));
        }
        else if (request.Config.Auth is { HeaderName: { } name, HeaderValue: { } value })
        {
            headers.Add(new(name, value));
        }

        var response = await http.SendAsync(url, request.Body, method, headers, request.Http, cancellationToken);
        if (response.Error is { } error)
        {
            return new LlmSubrequestResult(null, 0, "request to ai service failed: " + error);
        }

        return response.Status > LastSuccessStatus
            ? new LlmSubrequestResult(response.Body, response.Status, "status code " + response.Status.ToString(CultureInfo.InvariantCulture))
            : new LlmSubrequestResult(response.Body, response.Status, null);
    }
}
