using System.Buffers;
using System.Text;
using Microsoft.Extensions.Logging;
using WoodRun.Core.Lua;
using WoodRun.Core.Protobuf;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewayResponseBody
{
    public static ReadOnlyMemory<byte> Transcode(ProtoSchema schema, string outputType, ReadOnlyMemory<byte> body, ILogger logger)
    {
        var output = new ArrayBufferWriter<byte>();
        var rest = body.Span;
        while (GrpcFrames.TryUnframe(rest, out var message, out rest))
        {
            var decoded = schema.Decode(outputType, message);
            if (!decoded.IsDecoded)
            {
                GrpcGatewayLog.DecodeFailed(logger, decoded.Error!);
                return body;
            }

            var json = CjsonText.Encode(decoded.Value, escapeForwardSlash: true, emptyArrayAsObject: false);
            Encoding.Latin1.GetBytes(json, output);
        }

        return output.WrittenCount > 0 ? output.WrittenMemory : rest.ToArray();
    }
}
