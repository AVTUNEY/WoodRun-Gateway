using System.Buffers;
using System.Text;
using WoodRun.Core.Lua;
using WoodRun.Core.Protobuf;
using WoodRun.Schema.Errors;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal sealed class GrpcWebTranscoder
{
    private const string MissingProto = "transcoding requests require a .proto file defining the service";
    private const string UnknownPath = "Unknown path ";
    private const string InvalidBase64 = "invalid base64 request body";
    private const string MissingFrame = "incomplete grpc frame in request body";

    private readonly GrpcWebEncoding _encoding;
    private readonly ProtoSchema? _schema;
    private readonly string _inputType;
    private readonly string _outputType;

    private GrpcWebTranscoder(string? mimeType, GrpcWebEncoding encoding, ProtoSchema? schema, string inputType, string outputType)
    {
        MimeType = mimeType;
        _encoding = encoding;
        _schema = schema;
        _inputType = inputType;
        _outputType = outputType;
    }

    public string? MimeType { get; }

    public bool HasGrpcFraming => _encoding.HasGrpcFraming;

    public static (GrpcWebTranscoder? Transcoder, string? Error) Create(string? mimeType, string path, GrpcWebMethods? methods)
    {
        var encoding = GrpcWebMimeTypes.For(mimeType);
        if (encoding.IsProtoMessage)
        {
            return (new GrpcWebTranscoder(mimeType, encoding, null, "", ""), null);
        }

        if (methods is null)
        {
            return (null, MissingProto);
        }

        var schema = methods.Schema ?? throw new InvalidOperationException(methods.LoadError);
        return methods.TryFind(path, out var input, out var output)
            ? (new GrpcWebTranscoder(mimeType, encoding, schema, input, output), null)
            : (null, string.Concat(UnknownPath, LuaPrettyText.Quote(path)));
    }

    public (byte[]? Body, string? Error) Upstream(byte[] body)
    {
        if (_encoding.IsBase64Text)
        {
            if (GrpcWebBase64.Decode(body) is not { } decoded)
            {
                return (null, InvalidBase64);
            }

            body = decoded;
        }

        if (!_encoding.IsKnown || _encoding.IsProtoMessage)
        {
            return (body, null);
        }

        var message = (ReadOnlySpan<byte>)body;
        if (_encoding.HasGrpcFraming && !GrpcFrames.TryUnframe(body, out message, out _))
        {
            return (null, MissingFrame);
        }

        var json = CjsonText.DecodeByteStrings(message);
        if (!json.IsValid)
        {
            return (null, json.Error);
        }

        var encoded = _schema!.Encode(_inputType, json.Value);
        return encoded.Bytes is { } bytes ? (GrpcFrames.Frame(GrpcFrames.MessageFlag, bytes), null) : (null, encoded.Error);
    }

    public (ReadOnlyMemory<byte> Body, string? Error) Downstream(ReadOnlyMemory<byte> body)
    {
        if (!_encoding.IsProtoMessage)
        {
            var (json, error) = DecodeMessages(body.Span);
            if (error is not null)
            {
                return (body, error);
            }

            body = json;
        }

        return (_encoding.IsBase64Text ? GrpcWebBase64.Encode(body.Span) : body, null);
    }

    public byte[] Trailer(string status, string message)
    {
        var text = new ArrayBufferWriter<byte>();
        text.Write("grpc-status:"u8);
        Encoding.UTF8.GetBytes(status, text);
        text.Write("\r\ngrpc-message:"u8);
        Encoding.UTF8.GetBytes(message, text);
        text.Write("\r\n"u8);
        var frame = GrpcFrames.Frame(GrpcFrames.TrailerFlag, text.WrittenSpan);
        return _encoding.IsBase64Text ? GrpcWebBase64.Encode(frame) : frame;
    }

    private (byte[] Json, string? Error) DecodeMessages(ReadOnlySpan<byte> rest)
    {
        using var output = new MemoryStream();
        while (GrpcFrames.TryUnframe(rest, out var message, out rest))
        {
            var decoded = _schema!.Decode(_outputType, message);
            if (!decoded.IsDecoded)
            {
                return ([], decoded.Error);
            }

            var json = Encoding.Latin1.GetBytes(CjsonText.Encode(decoded.Value, escapeForwardSlash: true, emptyArrayAsObject: false));
            output.Write(_encoding.HasGrpcFraming ? GrpcFrames.Frame(GrpcFrames.MessageFlag, json) : json);
        }

        return (output.ToArray(), null);
    }
}
