using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Auth.KeyAuth;

internal sealed class KeyAuthPlugin(KeyAuthConfig config, CredentialIndex credentials) : IPluginHandler, IAccessPhase
{
    private const string Options = "OPTIONS";
    private const string NoApiKey = "No API key found in request";
    private const string InvalidCredentials = "Unauthorized";

    private readonly string _wwwAuthenticate = config.Realm is { } realm ? $"Key realm=\"{realm}\"" : "Key";

    public async ValueTask AccessAsync(PluginContext context)
    {
        if (!config.RunOnPreflight && context.Request.Method == Options)
        {
            return;
        }

        if (config.Anonymous is not { } anonymous)
        {
            if (await AuthenticateAsync(context) is { } failure)
            {
                context.Response.Error(401, failure, [new("WWW-Authenticate", _wwwAuthenticate)]);
            }

            return;
        }

        if (context.Client.Credential is null && await AuthenticateAsync(context) is not null)
        {
            AnonymousConsumer.Apply(context, anonymous);
        }
    }

    private async ValueTask<string?> AuthenticateAsync(PluginContext context)
    {
        var search = await KeyAuthSearch.FindAsync(context, config);
        if (search.Duplicate)
        {
            return "Duplicate API key found";
        }

        if (string.IsNullOrEmpty(search.Key))
        {
            return NoApiKey;
        }

        if (credentials.Find(search.Key) is not { } credential)
        {
            return InvalidCredentials;
        }

        var consumer = credential.ConsumerId is { } consumerId ? context.Client.LoadConsumer(consumerId) : null;
        ConsumerHeaders.Authenticate(context, consumer, credential, credential.Id);
        return null;
    }
}
