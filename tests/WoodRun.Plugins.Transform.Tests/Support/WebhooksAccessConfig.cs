namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class WebhooksAccessConfig
{
    public const string DefaultHost = "webhooks.test";
    public const string LenientHost = "lenient.test";
    public const long LenientToleranceSecond = 4_000_000_000;

    public static string Build(int upstreamPort) => $$$"""
        {"_format_version":"3.0",
         "services":[{"name":"echo","url":"http://127.0.0.1:{{{upstreamPort}}}","routes":[
           {"name":"default","hosts":["{{{DefaultHost}}}"],"paths":["/"],
            "plugins":[{"name":"standard-webhooks","config":{"secret_v1":"{{{WebhooksSigner.Secret}}}"}}]},
           {"name":"lenient","hosts":["{{{LenientHost}}}"],"paths":["/"],
            "plugins":[{"name":"standard-webhooks","config":{"secret_v1":"{{{WebhooksSigner.Secret}}}","tolerance_second":{{{LenientToleranceSecond}}}}}]}]}]}
        """;
}
