using System.Text;
using WoodRun.Core.Lua;
using WoodRun.Core.Protobuf;

namespace WoodRun.Plugins.Transform.Tests.Protobuf;

internal static class ProtoCodec
{
    public static ProtoEncodeResult Encode(ProtoSchema schema, string type, string json)
    {
        var decoded = CjsonText.DecodeByteStrings(Encoding.UTF8.GetBytes(json));
        Assert.True(decoded.IsValid, decoded.Error);
        return schema.Encode(type, decoded.Value);
    }

    public static string Decode(ProtoSchema schema, string type, byte[] bytes)
    {
        var decoded = schema.Decode(type, bytes);
        Assert.True(decoded.IsDecoded, decoded.Error);
        return Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(CjsonText.Encode(decoded.Value, escapeForwardSlash: true, emptyArrayAsObject: false)));
    }

    public static string RoundTrip(ProtoSchema schema, string type, string json)
    {
        var encoded = Encode(schema, type, json);
        Assert.True(encoded.IsEncoded, encoded.Error);
        return Decode(schema, type, encoded.Bytes!);
    }
}
