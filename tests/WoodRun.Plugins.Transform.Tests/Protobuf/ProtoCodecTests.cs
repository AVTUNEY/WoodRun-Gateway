using WoodRun.Core.Protobuf;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.Protobuf;

public sealed class ProtoCodecTests : IDisposable
{
    private const string Scalars = ".codec.Scalars";
    private const string Containers = ".codec.Containers";

    private readonly GrpcProtoDirectory _directory = new();
    private readonly ProtoSchema _schema;

    public ProtoCodecTests() => _schema = _directory.Load(ProtoCodecSchemas.Proto3);

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Decodes_proto3_defaults_for_every_scalar()
    {
        var json = ProtoCodec.Decode(_schema, Scalars, []);

        Assert.Equal("""{"i32":0,"i64":0,"u32":0,"u64":0,"s32":0,"s64":0,"f32":0,"f64":0,"sf32":0,"sf64":0,"fl":0,"db":0,"flag":false,"text":"","data":"","color":"RED"}""", json);
    }

    [Fact]
    public void Decodes_empty_containers_and_leaves_out_messages_and_oneofs()
    {
        Assert.Equal("""{"numbers":[],"names":[],"counts":{},"labels":{},"items":[]}""", ProtoCodec.Decode(_schema, Containers, []));
    }

    [Fact]
    public void Round_trips_scalars_with_lua_number_formatting()
    {
        var json = ProtoCodec.RoundTrip(_schema, Scalars, """
            {"i32":-5,"i64":"9007199254740993","u32":4294967295,"u64":1e15,"s32":-3,"s64":-4,"f32":7,"sf32":-8,"sf64":-9,
             "fl":0.1,"db":1.5,"flag":"no","text":"hé /","color":"BLUE"}
            """);

        Assert.Equal("""{"i32":-5,"i64":9.007199254741e+15,"u32":4294967295,"u64":1e+15,"s32":-3,"s64":-4,"f32":7,"f64":0,"sf32":-8,"sf64":-9,"fl":0.10000000149012,"db":1.5,"flag":true,"text":"hé \/","data":"","color":"BLUE"}""", json);
    }

    [Theory]
    [InlineData("\"42\"", "42")]
    [InlineData("\" 0x10 \"", "16")]
    [InlineData("\"#123\"", "123")]
    [InlineData("2.9", "2")]
    [InlineData("-2.9", "-2")]
    public void Converts_lua_values_to_integers(string value, string expected) =>
        Assert.Contains($"\"i32\":{expected},", ProtoCodec.RoundTrip(_schema, Scalars, $$"""{"i32":{{value}}}"""), StringComparison.Ordinal);

    [Theory]
    [InlineData("""{"i32":"abc"}""")]
    [InlineData("""{"i32":true}""")]
    [InlineData("""{"text":1}""")]
    [InlineData("""{"text":null}""")]
    [InlineData("""{"db":{}}""")]
    [InlineData("""{"color":"PINK"}""")]
    public void Rejects_values_lua_protobuf_cannot_encode(string json) =>
        Assert.False(ProtoCodec.Encode(_schema, Scalars, json).IsEncoded);

    [Fact]
    public void Names_the_unknown_enum()
    {
        var encoded = ProtoCodec.Encode(_schema, Scalars, """{"color":"PINK"}""");

        Assert.Equal("can not encode unknown enum 'PINK' at field 'color'", encoded.Error);
    }

    [Theory]
    [InlineData("null", "true")]
    [InlineData("\"false\"", "true")]
    [InlineData("0", "true")]
    [InlineData("false", "false")]
    public void Encodes_booleans_with_lua_truthiness(string value, string expected) =>
        Assert.Contains($"\"flag\":{expected},", ProtoCodec.RoundTrip(_schema, Scalars, $$"""{"flag":{{value}}}"""), StringComparison.Ordinal);

    [Fact]
    public void Encodes_enums_by_number_and_keeps_unknown_numbers()
    {
        Assert.Contains("\"color\":\"GREEN\"", ProtoCodec.RoundTrip(_schema, Scalars, """{"color":1}"""), StringComparison.Ordinal);
        Assert.Contains("\"color\":7", ProtoCodec.RoundTrip(_schema, Scalars, """{"color":7}"""), StringComparison.Ordinal);
    }

    [Fact]
    public void Ignores_unknown_keys_and_array_tables()
    {
        Assert.Equal(ProtoCodec.Decode(_schema, Scalars, []), ProtoCodec.RoundTrip(_schema, Scalars, """{"unknown":1,"other":{"x":1}}"""));
        Assert.Equal(ProtoCodec.Decode(_schema, Scalars, []), ProtoCodec.RoundTrip(_schema, Scalars, "[1,2]"));
    }

    [Fact]
    public void Rejects_a_top_level_value_that_is_not_a_table() =>
        Assert.Equal("table expected, got string", ProtoCodec.Encode(_schema, Scalars, "\"x\"").Error);

    [Fact]
    public void Keeps_binary_bytes_as_lua_byte_strings()
    {
        var decoded = _schema.Decode(Scalars, [0x7A, 0x02, 0xFF, 0x00]);

        Assert.Equal("ÿ\u0000", decoded.Value!["data"]!.GetValue<string>());
    }

    [Fact]
    public void Skips_unknown_fields_and_groups()
    {
        byte[] wire = [0xF8, 0x06, 0x01, 0x8B, 0x06, 0x08, 0x01, 0x8C, 0x06, 0x08, 0x05];

        Assert.Contains("\"i32\":5,", ProtoCodec.Decode(_schema, Scalars, wire), StringComparison.Ordinal);
    }

    [Fact]
    public void Fails_on_a_wire_type_mismatch()
    {
        var decoded = _schema.Decode(Scalars, [0x70, 0x01]);

        Assert.False(decoded.IsDecoded);
        Assert.Contains("'text'", decoded.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Fails_on_truncated_data() => Assert.False(_schema.Decode(Scalars, [0x72, 0x05, 0x61]).IsDecoded);
}
