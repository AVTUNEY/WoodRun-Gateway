using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.KeyAuth;

namespace WoodRun.Plugins.Auth.BasicAuth;

internal sealed class BasicAuthPlugin(BasicAuthConfig config, CredentialIndex credentials) : IPluginHandler, IAccessPhase
{
    private const string Authorization = "authorization";
    private const string ProxyAuthorization = "proxy-authorization";

    private readonly string _wwwAuthenticate = "Basic realm=\"" + config.Realm + "\"";

    public ValueTask AccessAsync(PluginContext context)
    {
        if (config.Anonymous is { } anonymous && context.Client.Credential is not null)
        {
            return ValueTask.CompletedTask;
        }

        if (Authenticate(context))
        {
            return ValueTask.CompletedTask;
        }

        if (config.Anonymous is { } fallback)
        {
            AnonymousConsumer.Apply(context, fallback);
            return ValueTask.CompletedTask;
        }

        context.Response.Error(401, "Unauthorized", [new("WWW-Authenticate", _wwwAuthenticate)]);
        return ValueTask.CompletedTask;
    }

    private bool Authenticate(PluginContext context)
    {
        var authorization = context.Request.GetHeader(Authorization);
        var proxyAuthorization = context.Request.GetHeader(ProxyAuthorization);
        if (authorization is null && proxyAuthorization is null)
        {
            return false;
        }

        var given = Retrieve(context, ProxyAuthorization, proxyAuthorization);
        var credential = given is { } proxyGiven ? credentials.Find(proxyGiven.Username) : null;
        if (credential is null)
        {
            given = Retrieve(context, Authorization, authorization);
            if (given is not { } authorizationGiven)
            {
                return false;
            }

            credential = credentials.Find(authorizationGiven.Username);
        }

        if (credential is null || credential.ConsumerId is not { } consumerId || !IsValid(credential, consumerId, given!.Value.Password))
        {
            return false;
        }

        ConsumerHeaders.Authenticate(context, context.Client.LoadConsumer(consumerId), credential, given.Value.Username);
        return true;
    }

    private (string Username, string Password)? Retrieve(PluginContext context, string header, string? value)
    {
        var parsed = BasicAuthCredentials.Parse(value);
        if (config.HideCredentials)
        {
            context.ServiceRequest.ClearHeader(header);
        }

        return parsed;
    }

    private static bool IsValid(Credential credential, string consumerId, string password) =>
        credential.Json.TryGetProperty("password", out var stored)
        && stored.GetString() == BasicAuthPasswords.Hash(consumerId, password);
}
