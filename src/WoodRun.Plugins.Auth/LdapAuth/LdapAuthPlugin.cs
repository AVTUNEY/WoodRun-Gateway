using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.KeyAuth;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapAuthPlugin(LdapAuthConfig config, LdapAuthVerifier verifier) : IPluginHandler, IAccessPhase
{
    private const string Authorization = "authorization";
    private const string ProxyAuthorization = "proxy-authorization";
    private const string Unauthorized = "Unauthorized";
    private const string WwwAuthenticate = "WWW-Authenticate";
    private const string LegacyHeaderType = "ldap";
    private const string LegacyScheme = "LDAP";
    private const string MissingScheme = "nil";

    private readonly IReadOnlyList<KeyValuePair<string, string>> _challenge = Challenge(config);

    public ValueTask AccessAsync(PluginContext context)
    {
        if (config.Anonymous is not null && context.Client.Credential is not null)
        {
            return ValueTask.CompletedTask;
        }

        var authentication = AuthenticateAsync(context);
        if (!authentication.IsCompletedSuccessfully)
        {
            return CompleteAsync(context, authentication);
        }

        Complete(context, authentication.Result);
        return ValueTask.CompletedTask;
    }

    private ValueTask<LdapCredential?> AuthenticateAsync(PluginContext context)
    {
        var authorization = context.Request.GetHeader(Authorization);
        var proxyAuthorization = context.Request.GetHeader(ProxyAuthorization);
        if (proxyAuthorization is null)
        {
            return authorization is null ? default : verifier.VerifyAsync(authorization);
        }

        var proxied = verifier.VerifyAsync(proxyAuthorization);
        if (!proxied.IsCompletedSuccessfully)
        {
            return FallBackAsync(proxied, authorization);
        }

        var credential = proxied.Result;
        return credential is not null || authorization is null ? new ValueTask<LdapCredential?>(credential) : verifier.VerifyAsync(authorization);
    }

    private async ValueTask<LdapCredential?> FallBackAsync(ValueTask<LdapCredential?> proxied, string? authorization) =>
        await proxied ?? (authorization is null ? null : await verifier.VerifyAsync(authorization));

    private async ValueTask CompleteAsync(PluginContext context, ValueTask<LdapCredential?> authentication) =>
        Complete(context, await authentication);

    private void Complete(PluginContext context, LdapCredential? credential)
    {
        if (credential is not null)
        {
            if (config.HideCredentials)
            {
                context.ServiceRequest.ClearHeader(Authorization);
                context.ServiceRequest.ClearHeader(ProxyAuthorization);
            }

            ConsumerHeaders.Authenticate(context, null, credential.Credential, credential.Username);
            return;
        }

        if (config.Anonymous is { } anonymous)
        {
            AnonymousConsumer.Apply(context, anonymous);
            return;
        }

        context.Response.Error(401, Unauthorized, _challenge);
    }

    private static IReadOnlyList<KeyValuePair<string, string>> Challenge(LdapAuthConfig config)
    {
        var scheme = config.HeaderType == LegacyHeaderType ? LegacyScheme : config.HeaderType;
        var value = config.Realm is { } realm ? string.Concat(scheme ?? MissingScheme, " realm=\"", realm, "\"") : scheme;
        return value is null ? [] : [new(WwwAuthenticate, value)];
    }
}
