using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<PathHandling>))]
public enum PathHandling
{
    [JsonStringEnumMemberName("v0")]
    V0,

    [JsonStringEnumMemberName("v1")]
    V1,
}
