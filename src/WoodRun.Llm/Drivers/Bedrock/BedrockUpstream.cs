using System.Globalization;
using System.Text;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockUpstream
{
    public const string Converse = "converse";
    public const string ConverseStream = "converse-stream";

    private static readonly CompositeFormat _baseUrl = CompositeFormat.Parse(LlmUpstreamUrls.Format(LlmProviders.Bedrock)!);

    public static string? Url(LlmConfig config, LlmModelConfig model, string region, string operation)
    {
        if (model.Options?.UpstreamUrl is { } upstreamUrl)
        {
            return upstreamUrl;
        }

        if (LlmUpstreamUrls.Operation(LlmProviders.Bedrock, config.RouteType) is not { } path)
        {
            return null;
        }

        var baseUrl = string.Format(CultureInfo.InvariantCulture, _baseUrl, region);
        return baseUrl + string.Format(CultureInfo.InvariantCulture, path.Path, model.Name, operation);
    }

    public static string? Method(LlmConfig config) => LlmUpstreamUrls.Operation(LlmProviders.Bedrock, config.RouteType)?.Method;
}
