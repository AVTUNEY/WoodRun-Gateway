using WoodRun.Core.Protobuf;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.Protobuf;

public sealed class ProtoContainerTests : IDisposable
{
    private const string Containers = ".codec.Containers";

    private readonly GrpcProtoDirectory _directory = new();
    private readonly ProtoSchema _schema;

    public ProtoContainerTests() => _schema = _directory.Load(ProtoCodecSchemas.Proto3);

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Round_trips_packed_repeated_fields_maps_and_nested_messages()
    {
        var json = ProtoCodec.RoundTrip(_schema, Containers, """
            {"numbers":[1,2,300],"names":["a","b"],"counts":{"x":1},"items":[{"i32":1}],"single":{"text":"s"}}
            """);

        Assert.StartsWith("""{"numbers":[1,2,300],"names":["a","b"],"counts":{"x":1},"labels":{},"items":[{"i32":1,""", json, StringComparison.Ordinal);
        Assert.Contains(""","single":{"i32":0,""", json, StringComparison.Ordinal);
        Assert.Contains(""","text":"s",""", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Writes_packed_encoding_for_proto3_scalars()
    {
        var encoded = ProtoCodec.Encode(_schema, Containers, """{"numbers":[1,2]}""");

        Assert.Equal([0x0A, 0x02, 0x01, 0x02], encoded.Bytes);
    }

    [Fact]
    public void Reads_unpacked_repeated_scalars() =>
        Assert.StartsWith("""{"numbers":[1,2],""", ProtoCodec.Decode(_schema, Containers, [0x08, 0x01, 0x08, 0x02]), StringComparison.Ordinal);

    [Fact]
    public void Ignores_an_object_given_for_a_repeated_field() =>
        Assert.StartsWith("""{"numbers":[],""", ProtoCodec.RoundTrip(_schema, Containers, """{"numbers":{"a":1}}"""), StringComparison.Ordinal);

    [Fact]
    public void Rejects_a_scalar_given_for_a_repeated_field() =>
        Assert.False(ProtoCodec.Encode(_schema, Containers, """{"numbers":1}""").IsEncoded);

    [Fact]
    public void Shapes_integer_keyed_maps_like_cjson_arrays()
    {
        Assert.Contains(""","labels":["x","y"]""", ProtoCodec.RoundTrip(_schema, Containers, """{"labels":{"1":"x","2":"y"}}"""), StringComparison.Ordinal);
        Assert.Contains(""","labels":{"20":"z"}""", ProtoCodec.RoundTrip(_schema, Containers, """{"labels":{"20":"z"}}"""), StringComparison.Ordinal);
        Assert.Contains(""","labels":{"-1":"z"}""", ProtoCodec.RoundTrip(_schema, Containers, """{"labels":{"-1":"z"}}"""), StringComparison.Ordinal);
    }

    [Fact]
    public void Names_the_active_oneof_member()
    {
        var json = ProtoCodec.RoundTrip(_schema, Containers, """{"digit":3}""");

        Assert.EndsWith(""","items":[],"choice":"digit","digit":3}""", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Encodes_a_set_proto3_optional_field_even_when_zero() =>
        Assert.EndsWith(""","_maybe":"maybe","maybe":0}""", ProtoCodec.RoundTrip(_schema, Containers, """{"maybe":0}"""), StringComparison.Ordinal);

    [Fact]
    public void Converts_timestamps_from_and_to_iso_text()
    {
        var json = ProtoCodec.RoundTrip(_schema, Containers, """{"at":"2020-01-02T03:04:05.250+02:00"}""");

        Assert.EndsWith(""","at":"2020-01-02T01:04:05"}""", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"at":{"seconds":1}}""", "expected time string, got (table)")]
    [InlineData("""{"at":"yesterday"}""", "invalid date 'yesterday'")]
    public void Rejects_timestamps_that_are_not_date_strings(string json, string error) =>
        Assert.Equal(error, ProtoCodec.Encode(_schema, Containers, json).Error);

    [Fact]
    public void Leaves_proto2_defaults_out_and_keeps_explicit_zeros()
    {
        using var directory = new GrpcProtoDirectory();
        var schema = directory.Load(ProtoCodecSchemas.Proto2);

        Assert.Equal("{}", ProtoCodec.Decode(schema, ".legacy.Old", []));
        Assert.Equal("""{"a":0,"list":[1]}""", ProtoCodec.RoundTrip(schema, ".legacy.Old", """{"a":0,"list":[1]}"""));
    }

    [Fact]
    public void Frames_and_unframes_grpc_messages()
    {
        var frame = GrpcFrames.Frame(GrpcFrames.TrailerFlag, "ab"u8);

        Assert.Equal([0x80, 0, 0, 0, 2, (byte)'a', (byte)'b'], frame);
        Assert.True(GrpcFrames.TryUnframe([.. frame, 9], out var message, out var rest));
        Assert.Equal("ab"u8.ToArray(), message.ToArray());
        Assert.Equal([9], rest.ToArray());
        Assert.False(GrpcFrames.TryUnframe(frame.AsSpan(0, 6), out _, out _));
    }
}
