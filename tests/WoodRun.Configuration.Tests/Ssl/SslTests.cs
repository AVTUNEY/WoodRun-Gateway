using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Ssl;

public sealed class SslTests
{
    [Fact]
    public void Load_AcceptsAndDecodesValidBase64Values()
    {
        var properties = MaterialByProperty();
        var overrides = new Dictionary<string, ConfigurationValue>
        {
            ["ssl_cipher_suite"] = "old",
            ["client_ssl"] = "on",
            ["role"] = "control_plane",
            ["database"] = "postgres",
            ["status_listen"] = "127.0.0.1:123 ssl",
            ["proxy_listen"] = "127.0.0.1:456 ssl",
            ["admin_listen"] = "127.0.0.1:789 ssl",
            ["admin_gui_listen"] = "127.0.0.1:8445 ssl",
        };
        foreach (var (name, value) in properties)
        {
            overrides[name] = TestConfiguration.Base64(value);
        }

        var result = TestConfiguration.Load(overrides: overrides);

        Assert.Null(result.Error);
        foreach (var (name, decoded) in properties)
        {
            switch (result.Configuration!.Values[name])
            {
                case ListValue list:
                    Assert.All(list.Items, item => Assert.Equal(decoded, item));
                    break;
                case StringValue text:
                    Assert.Equal(decoded, text.Value);
                    break;
                default:
                    Assert.Fail(name + " has an unexpected type");
                    break;
            }
        }
    }

    private static Dictionary<string, string> MaterialByProperty()
    {
        var certificate = TestConfiguration.Pem("cert.pem");
        var caCertificate = TestConfiguration.Pem("cert_ca.pem");
        var key = TestConfiguration.Pem("key.pem");
        return new Dictionary<string, string>
        {
            ["ssl_cert"] = certificate,
            ["ssl_cert_key"] = key,
            ["admin_ssl_cert"] = certificate,
            ["admin_ssl_cert_key"] = key,
            ["admin_gui_ssl_cert"] = certificate,
            ["admin_gui_ssl_cert_key"] = key,
            ["status_ssl_cert"] = certificate,
            ["status_ssl_cert_key"] = key,
            ["client_ssl_cert"] = certificate,
            ["client_ssl_cert_key"] = key,
            ["cluster_cert"] = certificate,
            ["cluster_cert_key"] = key,
            ["cluster_ca_cert"] = caCertificate,
            ["ssl_dhparam"] = TestConfiguration.Pem("dhparam.pem"),
            ["lua_ssl_trusted_certificate"] = caCertificate,
        };
    }
}
