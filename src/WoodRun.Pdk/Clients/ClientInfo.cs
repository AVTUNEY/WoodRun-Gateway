using System.Net;
using WoodRun.Core.Entities;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Clients;

public readonly struct ClientInfo(PluginContext context)
{
    public IPAddress? Ip => Normalize(context.Http.Connection.RemoteIpAddress);

    public IPAddress? ForwardedIp => context.ClientIp;

    public int Port => context.Http.Connection.RemotePort;

    public Consumer? Consumer => context.Consumer;

    public Credential? Credential => context.Credential;

    public void Authenticate(Consumer? consumer, Credential? credential)
    {
        if (consumer is null && credential is null)
        {
            throw new ArgumentException("either credential or consumer must be provided");
        }

        context.Consumer = consumer;
        context.Credential = credential;
    }

    public Consumer? LoadConsumer(string idOrUsername, bool searchByUsername = false)
    {
        ArgumentNullException.ThrowIfNull(idOrUsername);
        var consumers = context.Snapshot.Consumers;
        return consumers.FindById(idOrUsername) ?? (searchByUsername ? consumers.FindByEndpointKey(idOrUsername) : null);
    }

    private static IPAddress? Normalize(IPAddress? address) => address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;
}
