namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal static class AcmeDeclarations
{
    public const string DummyId = "ZR02iVO6PFywzFLj6igWHd6fnK2R07C-97dkQKC7vJo";
    public const string DoDomain = "acme.noatld";
    public const string SkipDomain = "notacme.noatld";
    public const string Ipv4Domain = "10.42.0.42";

    public static string Gateway(string acmeConfig, bool keyAuth = false, string extraPlugins = "") => $$"""
        {"_format_version":"3.0",
         "services":[{"name":"closed","url":"http://127.0.0.1:9","routes":[{"name":"all","paths":["/"]}]}],
         "plugins":[{"name":"acme","config":{{acmeConfig}}}{{(keyAuth ? ",{\"name\":\"key-auth\"}" : "")}}{{extraPlugins}}]}
        """;

    public static string WithoutAcme(bool keyAuth) => $$"""
        {"_format_version":"3.0",
         "services":[{"name":"closed","url":"http://127.0.0.1:9","routes":[{"name":"all","paths":["/"]}]}],
         "plugins":[{{(keyAuth ? "{\"name\":\"key-auth\"}" : "")}}]}
        """;

    public static string Issuing(string directory, string extra = "") =>
        $$"""{"account_email":"someone@somedomain.test","api_uri":"{{directory}}","cert_type":"ecc","domains":["acme.test","*.wild.test"]{{extra}}}""";
}
