using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<Protocol>))]
public enum Protocol
{
    [JsonStringEnumMemberName("http")]
    Http,

    [JsonStringEnumMemberName("https")]
    Https,

    [JsonStringEnumMemberName("tcp")]
    Tcp,

    [JsonStringEnumMemberName("tls")]
    Tls,

    [JsonStringEnumMemberName("udp")]
    Udp,

    [JsonStringEnumMemberName("tls_passthrough")]
    TlsPassthrough,

    [JsonStringEnumMemberName("grpc")]
    Grpc,

    [JsonStringEnumMemberName("grpcs")]
    Grpcs,
}
