using WoodRun.Core.Entities;

namespace WoodRun.Router.Transform;

public static class ProtocolNames
{
    public static string Of(Protocol protocol) => protocol switch
    {
        Protocol.Http => "http",
        Protocol.Https => "https",
        Protocol.Tcp => "tcp",
        Protocol.Tls => "tls",
        Protocol.Udp => "udp",
        Protocol.Grpc => "grpc",
        Protocol.Grpcs => "grpcs",
        Protocol.TlsPassthrough => "tls_passthrough",
        _ => protocol.ToString().ToLowerInvariant(),
    };
}
