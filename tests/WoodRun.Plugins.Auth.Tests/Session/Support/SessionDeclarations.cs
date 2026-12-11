namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal static class SessionDeclarations
{
    public const string ConsumerId = "5a3b7f1e-0d1c-4d8e-9a2b-0c1d2e3f4a5b";
    public const string CredentialId = "6b4c8a2f-1e2d-4e9f-8b3c-1d2e3f4a5b6c";
    public const string ApiKey = "coop-key";
    public const string AnonymousId = "7c5d9b3a-2f3e-4fa0-9c4d-2e3f4a5b6c7d";

    public static string Config(int upstreamPort, params string[] routes) => $$$"""
        {"_format_version":"3.0",
         "consumers":[
           {"id":"{{{ConsumerId}}}","username":"coop","keyauth_credentials":[{"id":"{{{CredentialId}}}","key":"{{{ApiKey}}}"}]},
           {"id":"{{{AnonymousId}}}","username":"anon","plugins":[{"name":"request-termination","config":{"status_code":403,"message":"So it goes."}}]}],
         "services":[{"name":"upstream","url":"http://127.0.0.1:{{{upstreamPort}}}","routes":[{{{string.Join(",", routes)}}}]}]}
        """;

    public static string Route(string name, string path, string host, params string[] plugins) => $$$"""
        {"name":"{{{name}}}","paths":["{{{path}}}"],"hosts":["{{{host}}}"],"plugins":[{{{string.Join(",", [.. plugins, KeyAuth])}}}]}
        """;

    public static string SessionPlugin(string config = "{}") => $$$"""{"name":"session","config":{{{config}}}}""";

    public static string Groups(params string[] groups) =>
        $$$"""{"name":"ctx-checker","config":{"ctx_kind":"ngx.ctx","ctx_set_field":"authenticated_groups","ctx_set_array":[{{{string.Join(",", groups.Select(static group => $"\"{group}\""))}}}]}}""";

    private static string KeyAuth => $$$"""{"name":"key-auth","config":{"anonymous":"{{{AnonymousId}}}"}}""";
}
