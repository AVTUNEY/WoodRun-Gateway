using System.Globalization;
using System.Text.RegularExpressions;
using WoodRun.Llm.Client;
using WoodRun.Llm.Schemas;

namespace WoodRun.Plugins.Ai;

internal sealed class AiTransformerSettings
{
    public required string Prompt { get; init; }

    public required LlmConfig Llm { get; init; }

    public required LlmHttpOptions Http { get; init; }

    public required int MaxRequestBodySize { get; init; }

    public Regex? ExtractPattern { get; private init; }

    public string? ExtractPatternError { get; private init; }

    public static AiTransformerSettings Create(IAiTransformerConfig config, LlmConfig llm)
    {
        ArgumentNullException.ThrowIfNull(config);
        var (pattern, error) = Compile(config.TransformationExtractPattern);
        return new AiTransformerSettings
        {
            Prompt = config.Prompt,
            Llm = llm,
            MaxRequestBodySize = config.MaxRequestBodySize,
            ExtractPattern = pattern,
            ExtractPatternError = error,
            Http = new LlmHttpOptions
            {
                Timeout = TimeSpan.FromMilliseconds(config.HttpTimeout),
                HttpsVerify = config.HttpsVerify,
                HttpProxy = ProxyUrl(config.HttpProxyHost, config.HttpProxyPort),
                HttpsProxy = ProxyUrl(config.HttpsProxyHost, config.HttpsProxyPort),
            },
        };
    }

    private static (Regex? Pattern, string? Error) Compile(string? pattern)
    {
        if (pattern is null)
        {
            return (null, null);
        }

        try
        {
            return (LlmClient.ResponsePattern(pattern), null);
        }
        catch (ArgumentException exception)
        {
            return (null, exception.Message);
        }
    }

    private static string? ProxyUrl(string? host, int? port) =>
        host is null ? null : string.Create(CultureInfo.InvariantCulture, $"http://{host}:{port}");
}
