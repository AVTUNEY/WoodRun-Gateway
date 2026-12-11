using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<HashInput>))]
public enum HashInput
{
    [JsonStringEnumMemberName("none")]
    None,

    [JsonStringEnumMemberName("consumer")]
    Consumer,

    [JsonStringEnumMemberName("ip")]
    Ip,

    [JsonStringEnumMemberName("header")]
    Header,

    [JsonStringEnumMemberName("cookie")]
    Cookie,

    [JsonStringEnumMemberName("path")]
    Path,

    [JsonStringEnumMemberName("query_arg")]
    QueryArg,

    [JsonStringEnumMemberName("uri_capture")]
    UriCapture,
}
