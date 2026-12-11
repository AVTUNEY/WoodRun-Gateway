using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.KeyAuth;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal sealed class HmacAuthPlugin(HmacAuthConfig config, HmacAuthCredentials credentials, TimeProvider time) : IPluginHandler, IAccessPhase
{
    private const int UnauthorizedStatus = 401;

    private readonly HmacAuthAuthenticator _authenticator = new(config, credentials, time);
    private readonly KeyValuePair<string, string>[] _challenge =
        [new("WWW-Authenticate", config.Realm is { } realm ? $"hmac realm=\"{realm}\"" : "hmac")];

    public ValueTask AccessAsync(PluginContext context)
    {
        if (config.Anonymous is not null && context.Client.Credential is not null)
        {
            return ValueTask.CompletedTask;
        }

        var attempt = _authenticator.Authenticate(context);
        if (attempt.Credential is { } credential && config.ValidateRequestBody)
        {
            return CompleteAfterBodyAsync(context, credential);
        }

        Complete(context, attempt);
        return ValueTask.CompletedTask;
    }

    private async ValueTask CompleteAfterBodyAsync(PluginContext context, HmacAuthCredential credential)
    {
        var attempt = await HmacAuthBody.IsValidAsync(context)
            ? HmacAuthAttempt.Success(credential)
            : HmacAuthAttempt.Fail(HmacAuthAuthenticator.SignatureNotSame);
        Complete(context, attempt);
    }

    private void Complete(PluginContext context, HmacAuthAttempt attempt)
    {
        if (attempt.Credential is { } credential)
        {
            var consumer = credential.Credential.ConsumerId is { } consumerId ? context.Client.LoadConsumer(consumerId) : null;
            ConsumerHeaders.Authenticate(context, consumer, credential.Credential, credential.Username);
            return;
        }

        if (config.Anonymous is { } anonymous)
        {
            AnonymousConsumer.Apply(context, anonymous);
            return;
        }

        context.Response.Error(UnauthorizedStatus, attempt.Failure, _challenge);
    }
}
