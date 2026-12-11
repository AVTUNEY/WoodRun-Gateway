using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<LoadBalancingAlgorithm>))]
public enum LoadBalancingAlgorithm
{
    [JsonStringEnumMemberName("round-robin")]
    RoundRobin,

    [JsonStringEnumMemberName("consistent-hashing")]
    ConsistentHashing,

    [JsonStringEnumMemberName("least-connections")]
    LeastConnections,

    [JsonStringEnumMemberName("latency")]
    Latency,
}
