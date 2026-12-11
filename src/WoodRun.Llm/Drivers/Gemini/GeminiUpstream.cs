using System.Globalization;
using System.Text;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiUpstream
{
    public const string GenerateContent = "generateContent";
    public const string StreamGenerateContent = "streamGenerateContent";

    private static readonly CompositeFormat _vertexBase = CompositeFormat.Parse(LlmUpstreamUrls.Format(LlmUpstreamUrls.GeminiVertex)!);

    public static string? Url(LlmConfig config, LlmModelConfig model, string operation)
    {
        if (model.Options?.UpstreamUrl is { } upstreamUrl)
        {
            return upstreamUrl;
        }

        if (model.Options?.Gemini is { ApiEndpoint: { } endpoint, ProjectId: { } project, LocationId: { } location })
        {
            return LlmUpstreamUrls.Operation(LlmUpstreamUrls.GeminiVertex, config.RouteType) is { } vertex
                ? string.Format(CultureInfo.InvariantCulture, _vertexBase, endpoint) + Format(vertex.Path, project, location, model.Name, operation)
                : null;
        }

        return LlmUpstreamUrls.Operation(LlmProviders.Gemini, config.RouteType) is { } path
            ? LlmUpstreamUrls.Format(LlmProviders.Gemini) + Format(path.Path, model.Name, operation)
            : null;
    }

    public static string? Method(LlmConfig config) => LlmUpstreamUrls.Operation(LlmProviders.Gemini, config.RouteType)?.Method;

    private static string Format(string template, params object?[] values) =>
        string.Format(CultureInfo.InvariantCulture, template, values);
}
