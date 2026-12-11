namespace WoodRun.Llm.Analytics;

public static class LlmLogKeys
{
    public const string Root = "ai";
    public const string ProxyNamespace = "proxy";
    public const string Usage = "usage";
    public const string Meta = "meta";
    public const string Payload = "payload";
    public const string Cache = "cache";
    public const string Request = "request";
    public const string Response = "response";
    public const string PluginId = "plugin_id";
    public const string ProviderName = "provider_name";
    public const string RequestModel = "request_model";
    public const string ResponseModel = "response_model";
    public const string LlmLatency = "llm_latency";
    public const string PromptTokens = "prompt_tokens";
    public const string CompletionTokens = "completion_tokens";
    public const string TotalTokens = "total_tokens";
    public const string TimePerToken = "time_per_token";
    public const string Cost = "cost";
    public const string VectorDb = "vector_db";
    public const string EmbeddingsProvider = "embeddings_provider";
    public const string EmbeddingsModel = "embeddings_model";
    public const string CacheStatus = "cache_status";

    public static string Key(string plugin, string container) => string.Concat(Root, ".", plugin, ".", container);

    public static string Key(string plugin, string container, string field) => string.Concat(Root, ".", plugin, ".", container, ".", field);
}
