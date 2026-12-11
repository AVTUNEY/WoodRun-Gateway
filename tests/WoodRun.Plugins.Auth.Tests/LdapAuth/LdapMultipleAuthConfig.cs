namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal static class LdapMultipleAuthConfig
{
    public const string AnonymousId = "2f1c7d4e-8a9b-4c3d-9e1f-5a6b7c8d9e01";
    public const string UserId = "7e3d2c1b-0a9f-4e8d-8c7b-6a5f4e3d2c10";
    public const string KeyAuthId = "4b5c6d7e-8f90-4a1b-9c2d-3e4f5a6b7c8d";

    private const string KeyAuth = "{\"name\":\"key-auth\",\"config\":{\"anonymous\":\"" + AnonymousId + "\"}}";

    public static string Create(int ldapPort, bool startTls, LdapEchoUpstream upstream) => $$"""
        {"_format_version":"3.0",
         "consumers":[
          {"id":"{{AnonymousId}}","username":"Anonymous"},
          {"id":"{{UserId}}","username":"Mickey","keyauth_credentials":[{"id":"{{KeyAuthId}}","key":"Mouse"}]}],
         "services":[
          {"name":"and","url":"http://127.0.0.1:{{upstream.HttpPort}}/request","routes":[
           {"name":"logical-and","hosts":["logical-and.test"],"plugins":[{{LdapAccessConfig.Plugin(ldapPort, startTls)}},{"name":"key-auth"}]}]},
          {"name":"or","url":"http://127.0.0.1:{{upstream.HttpPort}}/request","routes":[
           {"name":"logical-or","hosts":["logical-or.test"],"plugins":[
            {{LdapAccessConfig.Plugin(ldapPort, startTls, $$""","anonymous":"{{AnonymousId}}" """)}},
            {{KeyAuth}}]}]}]}
        """;
}
