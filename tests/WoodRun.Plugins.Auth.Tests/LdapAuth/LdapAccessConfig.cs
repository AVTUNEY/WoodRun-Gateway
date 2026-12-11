namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal static class LdapAccessConfig
{
    public const string AnonymousId = "6c8a2f5e-3c1b-4c55-9d0e-2b7f9a3e4d11";
    public const string NonexistingAnonymous = "0a3c9b8d-7e6f-4a5b-8c9d-1e2f3a4b5c6d";

    public static string Plugin(int ldapPort, bool startTls, string extra = "") =>
        $$"""{"name":"ldap-auth","config":{"ldap_host":"127.0.0.1","ldap_port":{{ldapPort}},"start_tls":{{Bool(startTls)}},"base_dn":"{{LdapTestServer.BaseDn}}","attribute":"cn"{{extra}}""" + "}}";

    public static string Access(int ldapPort, bool startTls, LdapEchoUpstream upstream) => $$"""
        {"_format_version":"3.0",
         "consumers":[{"id":"{{AnonymousId}}","username":"no-body"}],
         "plugins":[{{Plugin(ldapPort, startTls)}}],
         "services":[
          {"name":"echo","url":"http://127.0.0.1:{{upstream.HttpPort}}","routes":[
           {{Route("ldap.test", Plugin(ldapPort, startTls))}},
           {{Route("ldap2.test", Plugin(ldapPort, startTls, ""","hide_credentials":true,"cache_ttl":2,"realm":"test-ldap" """))}},
           {{Route("ldap3.test", Plugin(ldapPort, startTls, $$""","anonymous":"{{AnonymousId}}" """))}},
           {{Route("ldap4.test", Plugin(ldapPort, startTls, $$""","cache_ttl":2,"anonymous":"{{NonexistingAnonymous}}" """))}},
           {{Route("ldap5.test", Plugin(ldapPort, startTls, ""","header_type":"Basic" """))}},
           {"name":"ldap6.test","hosts":["ldap6.test"]},
           {{Route("ldap7.test", Plugin(ldapPort, startTls, ""","anonymous":"no-body" """))}},
           {{Route("ldap8.test", Plugin(ldapPort, startTls, ""","header_type":"Basic","realm":"test-ldap" """))}}]},
          {"name":"grpc","url":"grpc://127.0.0.1:{{upstream.GrpcPort}}","routes":[
           {"name":"grpc","protocols":["grpc"],"paths":["/hello.HelloService/"]}]}]}
        """;

    public static string Route(string host, string plugin) =>
        $$"""{"name":"{{host}}","hosts":["{{host}}"],"plugins":[{{plugin}}]}""";

    public static string Bool(bool value) => value ? "true" : "false";
}
