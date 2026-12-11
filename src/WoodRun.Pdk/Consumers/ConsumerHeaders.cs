using WoodRun.Core.Entities;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Consumers;

public static class ConsumerHeaders
{
    public const string ConsumerId = "X-Consumer-ID";
    public const string ConsumerCustomId = "X-Consumer-Custom-ID";
    public const string ConsumerUsername = "X-Consumer-Username";
    public const string CredentialIdentifier = "X-Credential-Identifier";
    public const string Anonymous = "X-Anonymous-Consumer";

    public static void Authenticate(PluginContext context, Consumer? consumer, Credential? credential, string? credentialIdentifier)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Client.Authenticate(consumer, credential);
        var request = context.ServiceRequest;
        Set(request, ConsumerId, consumer?.Id);
        Set(request, ConsumerCustomId, consumer?.CustomId);
        Set(request, ConsumerUsername, consumer?.Username);
        Set(request, CredentialIdentifier, credentialIdentifier);
        if (credential is null)
        {
            request.SetHeader(Anonymous, "true");
            return;
        }

        request.ClearHeader(Anonymous);
    }

    private static void Set(Requests.ServiceRequest request, string name, string? value)
    {
        if (value is null)
        {
            request.ClearHeader(name);
            return;
        }

        request.SetHeader(name, value);
    }
}
