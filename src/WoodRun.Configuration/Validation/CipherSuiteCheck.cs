using System.Text.RegularExpressions;
using WoodRun.Configuration.Properties;
using WoodRun.Configuration.Tls;

namespace WoodRun.Configuration.Validation;

internal sealed partial class CipherSuiteCheck : IConfigurationCheck
{
    private const string SuiteProperty = "ssl_cipher_suite";
    private const string DhParamProperty = "ssl_dhparam";
    private const string DisabledSecurityLevel = "0";

    private static readonly string[] _dhParamDirectives = ["nginx_http_ssl_dhparam", "nginx_stream_ssl_dhparam"];

    private static readonly string[] _confCommandDirectives =
    [
        "nginx_http_ssl_conf_command", "nginx_http_proxy_ssl_conf_command", "nginx_http_lua_ssl_conf_command",
        "nginx_http_grpc_ssl_conf_command", "nginx_stream_ssl_conf_command", "nginx_stream_proxy_ssl_conf_command",
        "nginx_stream_lua_ssl_conf_command",
    ];

    public void Check(ValidationContext context)
    {
        ApplySuite(context);
        CheckDhParam(context);
    }

    public static bool IsPredefinedDhGroup(string? value) => value is not null && KnownNames.PredefinedDhGroups.Contains(value);

    private static void ApplySuite(ValidationContext context)
    {
        var name = context.Values.GetString(SuiteProperty);
        if (name == CipherSuites.Custom)
        {
            return;
        }

        if (CipherSuites.Find(name) is not { } suite)
        {
            context.AddError("Undefined cipher suite " + (name ?? "nil"));
            return;
        }

        var values = context.Values;
        values.SetString("ssl_ciphers", suite.Ciphers);
        values.SetString("nginx_http_ssl_protocols", suite.Protocols);
        values.SetString("nginx_http_ssl_prefer_server_ciphers", suite.PreferServerCiphers);
        values.SetString("nginx_stream_ssl_protocols", suite.Protocols);
        values.SetString("nginx_stream_ssl_prefer_server_ciphers", suite.PreferServerCiphers);
        if (name != CipherSuites.Old)
        {
            values.SetString(DhParamProperty, suite.DhParams);
            values.SetString("nginx_http_ssl_dhparam", suite.DhParams);
            values.SetString("nginx_stream_ssl_dhparam", suite.DhParams);
            return;
        }

        WarnAboutSecurityLevel(context);
    }

    private static void WarnAboutSecurityLevel(ValidationContext context)
    {
        foreach (var directive in _confCommandDirectives)
        {
            if (context.Values.GetString(directive) is { } command && SecurityLevel().Match(command) is var match && (!match.Success || match.Groups[1].Value != DisabledSecurityLevel))
            {
                context.Warnings.Add(directive + ": Default @SECLEVEL=0 overridden, TLSv1.1 unavailable");
            }
        }
    }

    private static void CheckDhParam(ValidationContext context)
    {
        if (context.Values.GetString(DhParamProperty) is { } dhParam)
        {
            if (IsPredefinedDhGroup(dhParam) || context.FileSystem.Exists(dhParam))
            {
                return;
            }

            var decoded = Base64Text.TryDecode(dhParam);
            context.Values.SetString(DhParamProperty, decoded);
            if (!PemMaterial.IsDhParameters(decoded))
            {
                context.AddError("ssl_dhparam: failed loading certificate from " + decoded);
            }

            return;
        }

        foreach (var directive in _dhParamDirectives)
        {
            if (context.Values.GetString(directive) is { } file && !IsPredefinedDhGroup(file) && !context.FileSystem.Exists(file))
            {
                context.AddError(directive + ": no such file at " + file);
            }
        }
    }

    [GeneratedRegex("@SECLEVEL=([0-9]+)")]
    private static partial Regex SecurityLevel();
}
