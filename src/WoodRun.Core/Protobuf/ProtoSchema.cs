using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

public sealed class ProtoSchema
{
    private readonly IReadOnlyDictionary<string, ProtoMessage> _messages;

    internal ProtoSchema(IReadOnlyDictionary<string, ProtoMessage> messages, IReadOnlyList<ProtoRpcMethod> methods)
    {
        _messages = messages;
        Methods = methods;
    }

    public IReadOnlyList<ProtoRpcMethod> Methods { get; }

    public bool HasMessage(string typeName) => _messages.ContainsKey(typeName);

    public string? FieldTypeName(string typeName, string fieldName) =>
        _messages.TryGetValue(typeName, out var message) && message.FieldNamed(fieldName) is { } field ? field.TypeName : null;

    public ProtoEncodeResult Encode(string typeName, JsonNode? table)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        if (!_messages.TryGetValue(typeName, out var message))
        {
            return new ProtoEncodeResult(null, $"type '{typeName}' does not exists");
        }

        var encoder = new ProtoEncoder();
        var bytes = encoder.Encode(message, table);
        return new ProtoEncodeResult(bytes, encoder.Error);
    }

    public ProtoDecodeResult Decode(string typeName, ReadOnlySpan<byte> bytes)
    {
        ArgumentNullException.ThrowIfNull(typeName);
        if (!_messages.TryGetValue(typeName, out var message))
        {
            return new ProtoDecodeResult(null, $"type '{typeName}' does not exists");
        }

        var decoder = new ProtoDecoder();
        var value = decoder.DecodeMessage(message, bytes);
        return new ProtoDecodeResult(decoder.Error is null ? value : null, decoder.Error);
    }
}
