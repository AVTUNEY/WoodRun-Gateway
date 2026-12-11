using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<HealthcheckType>))]
public enum HealthcheckType
{
    [JsonStringEnumMemberName("tcp")]
    Tcp,

    [JsonStringEnumMemberName("http")]
    Http,

    [JsonStringEnumMemberName("https")]
    Https,

    [JsonStringEnumMemberName("grpc")]
    Grpc,

    [JsonStringEnumMemberName("grpcs")]
    Grpcs,
}
