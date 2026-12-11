namespace WoodRun.Llm.Filters;

public enum AiStage
{
    Setup,
    RequestIntrospection,
    RequestTransformation,
    RequestPostProcessing,
    ResponseIntrospection,
    ResponseTransformation,
    Streaming,
    ResponsePreProcessing,
    ResponsePostProcessing,
}
