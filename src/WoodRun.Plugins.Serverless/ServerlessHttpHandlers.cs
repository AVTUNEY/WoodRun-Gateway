namespace WoodRun.Plugins.Serverless;

internal static class ServerlessHttpHandlers
{
    public static HttpMessageInvoker Create(ServerlessNetwork network, bool verifyTls, double keepaliveMilliseconds, string? proxyUrl = null) =>
        network.ToAws().CreateInvoker(verifyTls, keepaliveMilliseconds, proxyUrl);
}
