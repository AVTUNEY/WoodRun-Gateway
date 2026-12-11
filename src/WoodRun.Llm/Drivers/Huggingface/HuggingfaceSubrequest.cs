using System.Globalization;
using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers.Huggingface;

internal static class HuggingfaceSubrequest
{
    private const string MissingEndpoint = "Could not parse the Hugging Face model endpoint";
    private const string RequestFailed = "Request to Hugging Face API failed: ";
    private const string ErrorStatus = "Hugging Face API returned status ";
    private const int FirstSuccessStatus = 200;
    private const int FirstRedirectStatus = 300;

    public static async ValueTask<LlmSubrequestResult> SendAsync(LlmHttp http, LlmSubrequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (HuggingfaceEndpoint.Url(request.Config.RouteType, request.Config.Model) is not { } url)
        {
            return new LlmSubrequestResult(null, 0, MissingEndpoint);
        }

        var headers = LlmUpstreamUrlSubrequest.Headers(request);
        var response = await http.SendAsync(url, request.Body, LlmUpstreamUrls.PostMethod, headers, request.Http, cancellationToken);
        if (response.Error is { } error)
        {
            return new LlmSubrequestResult(null, 0, RequestFailed + error);
        }

        return response.Status is >= FirstSuccessStatus and < FirstRedirectStatus
            ? new LlmSubrequestResult(response.Body, response.Status, null)
            : new LlmSubrequestResult(response.Body, response.Status, ErrorStatus + response.Status.ToString(CultureInfo.InvariantCulture));
    }
}
