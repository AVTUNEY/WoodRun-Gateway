using System.Globalization;
using System.Text;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Huggingface;

internal static class HuggingfaceEndpoint
{
    private const string ChatPath = "/v1/chat/completions";

    private static readonly CompositeFormat _modelUrlFormat = CompositeFormat.Parse(LlmUpstreamUrls.Format(LlmProviders.Huggingface)!);

    public static string? Url(string routeType, LlmModelConfig model)
    {
        string? baseUrl = null;
        if (model.Options?.UpstreamUrl is { } upstreamUrl)
        {
            baseUrl = upstreamUrl;
        }
        else if (model.Name is { } name)
        {
            baseUrl = string.Format(CultureInfo.InvariantCulture, _modelUrlFormat, name);
        }

        if (baseUrl is null)
        {
            return null;
        }

        return routeType == LlmRouteTypes.Completions ? baseUrl : baseUrl + ChatPath;
    }
}
