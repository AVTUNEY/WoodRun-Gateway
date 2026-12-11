namespace WoodRun.Clustering.Tests;

public sealed class ClusterProtocolTests
{
    [Fact]
    public void Decode_EncodedMessage_ReturnsTheSameMessage()
    {
        var message = new JsonObject { [ClusterProtocol.TypeField] = ClusterProtocol.PingType, [ClusterProtocol.ConfigHashField] = "abc" };

        var decoded = ClusterProtocol.Decode(ClusterProtocol.Encode(message));

        Assert.NotNull(decoded);
        Assert.True(JsonNode.DeepEquals(message, decoded));
        Assert.Equal(ClusterProtocol.PingType, ClusterProtocol.TypeOf(decoded));
    }

    [Fact]
    public void Decode_NotGzip_ReturnsNull() => Assert.Null(ClusterProtocol.Decode("not gzip"u8.ToArray()));

    [Fact]
    public void TypeOf_MessageWithoutType_ReturnsNull() => Assert.Null(ClusterProtocol.TypeOf(new JsonObject { ["type"] = 1 }));
}
