using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Requests;

public static class LlmModelTemplates
{
    public static LlmResult<LlmModelConfig> Resolve(LlmModelConfig model, ILlmRequestValues request)
    {
        ArgumentNullException.ThrowIfNull(model);
        var resolver = new LlmTemplateResolver(request);
        var resolved = model with
        {
            Provider = resolver.Apply(model.Provider) ?? model.Provider,
            Name = resolver.Apply(model.Name),
            Options = model.Options is { } options ? ResolveOptions(options, resolver) : null,
        };
        return resolver.Error is { } error ? LlmResults.Fail<LlmModelConfig>(error) : LlmResults.Ok<LlmModelConfig>(resolved);
    }

    private static LlmModelOptions ResolveOptions(LlmModelOptions options, LlmTemplateResolver resolver) => options with
    {
        AnthropicVersion = resolver.Apply(options.AnthropicVersion),
        AzureInstance = resolver.Apply(options.AzureInstance),
        AzureApiVersion = resolver.Apply(options.AzureApiVersion),
        AzureDeploymentId = resolver.Apply(options.AzureDeploymentId),
        Llama2Format = resolver.Apply(options.Llama2Format),
        MistralFormat = resolver.Apply(options.MistralFormat),
        UpstreamUrl = resolver.Apply(options.UpstreamUrl),
        UpstreamPath = resolver.Apply(options.UpstreamPath),
        Gemini = options.Gemini is { } gemini ? gemini with
        {
            ApiEndpoint = resolver.Apply(gemini.ApiEndpoint),
            ProjectId = resolver.Apply(gemini.ProjectId),
            LocationId = resolver.Apply(gemini.LocationId),
        } : null,
        Bedrock = options.Bedrock is { } bedrock ? bedrock with { AwsRegion = resolver.Apply(bedrock.AwsRegion) } : null,
    };
}
