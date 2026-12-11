using System.Globalization;
using System.Text;
using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers.Bedrock;

internal sealed class BedrockSubrequest(LlmHttp http, TimeProvider time)
{
    private const string JsonContentType = "application/json";
    private const int LastSuccessStatus = 299;
    private const string MissingIdentity = "AWS identity is not available";
    private const string UnsupportedRoute = "no bedrock operation for route type ";

    public async ValueTask<LlmSubrequestResult> SendAsync(LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Identity is not BedrockIdentity identity)
        {
            return new LlmSubrequestResult(null, 0, MissingIdentity);
        }

        var url = BedrockUpstream.Url(request.Config, request.Config.Model, identity.Region, BedrockUpstream.Converse);
        if (url is null || BedrockUpstream.Method(request.Config) is not { } method)
        {
            return new LlmSubrequestResult(null, 0, UnsupportedRoute + request.Config.RouteType);
        }

        var body = Encoding.UTF8.GetBytes(request.Body);
        var signed = await BedrockSigner.SignAsync(identity, method, LlmUrl.Parse(url), body, time, cancellationToken);
        if (!signed.IsSuccess)
        {
            return new LlmSubrequestResult(null, 0, null);
        }

        var headers = new List<KeyValuePair<string, string>> { new("Accept", JsonContentType), new("Content-Type", JsonContentType) };
        headers.AddRange(signed.Value!);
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
