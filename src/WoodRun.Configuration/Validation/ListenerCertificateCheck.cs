using System.Text.RegularExpressions;

namespace WoodRun.Configuration.Validation;

internal sealed partial class ListenerCertificateCheck : IConfigurationCheck
{
    private const string ProxyPrefix = "proxy_";
    private const string StreamListen = "stream_listen";

    private static readonly string[] _listenerPrefixes = [ProxyPrefix, "admin_", "admin_gui_", "status_"];

    public void Check(ValidationContext context)
    {
        foreach (var prefix in _listenerPrefixes)
        {
            if (IsSslEnabled(context, prefix))
            {
                CheckPair(context, prefix == ProxyPrefix ? string.Empty : prefix);
            }
        }
    }

    public static bool MentionsSsl(IEnumerable<string> listen) => SslFlag().IsMatch(string.Join(',', listen) + " ");

    private static bool IsSslEnabled(ValidationContext context, string prefix) =>
        MentionsSsl(context.Values.GetList(prefix + "listen"))
        || (prefix == ProxyPrefix && MentionsSsl(context.Values.GetList(StreamListen)));

    private static void CheckPair(ValidationContext context, string prefix)
    {
        var certificateProperty = prefix + "ssl_cert";
        var keyProperty = prefix + "ssl_cert_key";
        var certificates = context.Values.GetList(certificateProperty);
        var keys = context.Values.GetList(keyProperty);
        if (certificates.Length > 0 && keys.Length == 0)
        {
            context.AddError(keyProperty + " must be specified");
        }
        else if (keys.Length > 0 && certificates.Length == 0)
        {
            context.AddError(certificateProperty + " must be specified");
        }
        else if (certificates.Length != keys.Length)
        {
            context.AddError($"{certificateProperty} was specified {certificates.Length} times while {keyProperty} was specified {keys.Length} times");
        }

        context.Values.SetList(certificateProperty, [.. certificates.Select(certificate => InlineMaterial.Certificate(context, certificateProperty, certificate))]);
        context.Values.SetList(keyProperty, [.. keys.Select(key => InlineMaterial.Key(context, keyProperty, key))]);
    }

    [GeneratedRegex(@"[ \t\n\v\f\r]ssl[ \t\n\v\f\r,]")]
    private static partial Regex SslFlag();
}
