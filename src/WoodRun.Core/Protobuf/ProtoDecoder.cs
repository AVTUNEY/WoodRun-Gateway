using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoDecoder
{
    public string? Error { get; private set; }

    public JsonNode? DecodeMessage(ProtoMessage message, ReadOnlySpan<byte> bytes)
    {
        var table = new JsonObject();
        if (message.IsProto3)
        {
            ProtoDefaults.Apply(message, table);
        }

        var reader = new ProtoWireReader(bytes);
        while (!reader.AtEnd)
        {
            if (!reader.TryReadVarint(out var tag))
            {
                return Fail(message, "invalid tag");
            }

            var number = (int)(tag >> 3);
            var wireType = (ProtoWireType)(tag & 7);
            if (message.FieldNumbered(number) is { } field)
            {
                if (!ReadField(field, wireType, ref reader, table))
                {
                    return null;
                }
            }
            else if (!reader.TrySkip(wireType, number))
            {
                return Fail(message, "invalid wire data");
            }
        }

        ShapeMaps(message, table);
        return message.FullName == ProtoEncoder.TimestampType ? TimestampText(table) : table;
    }

    private bool ReadField(ProtoField field, ProtoWireType wireType, ref ProtoWireReader reader, JsonObject table)
    {
        if (field.IsMap)
        {
            return ReadMapEntry(field, wireType, ref reader, table);
        }

        if (field.IsRepeated)
        {
            if (table[field.Name] is not JsonArray items)
            {
                items = [];
                table[field.Name] = items;
            }

            return wireType == ProtoWireType.LengthDelimited && ProtoScalarTypes.IsPackable(field.Kind)
                ? ReadPacked(field, ref reader, items)
                : ReadInto(field, wireType, ref reader, items);
        }

        if (field.OneofName is { } oneof)
        {
            table[oneof] = field.Name;
        }

        if (!ReadValue(field, wireType, ref reader, out var value))
        {
            return false;
        }

        table[field.Name] = value;
        return true;
    }

    private bool ReadInto(ProtoField field, ProtoWireType wireType, ref ProtoWireReader reader, JsonArray items)
    {
        if (!ReadValue(field, wireType, ref reader, out var value))
        {
            return false;
        }

        items.Add(value);
        return true;
    }

    private bool ReadPacked(ProtoField field, ref ProtoWireReader reader, JsonArray items)
    {
        if (!reader.TryReadLengthDelimited(out var packed))
        {
            return Fail(field, "invalid packed data");
        }

        var inner = new ProtoWireReader(packed);
        var wireType = ProtoScalarCodec.WireTypeOf(field.Kind);
        while (!inner.AtEnd)
        {
            if (!ReadInto(field, wireType, ref inner, items))
            {
                return false;
            }
        }

        return true;
    }

    private bool ReadValue(ProtoField field, ProtoWireType wireType, ref ProtoWireReader reader, out JsonNode? value)
    {
        value = null;
        var expected = ProtoScalarCodec.WireTypeOf(field.Kind);
        if (wireType != expected)
        {
            return Fail(field, $"type mismatch, {expected} expected, got {wireType}");
        }

        if (expected == ProtoWireType.LengthDelimited)
        {
            return ReadLengthDelimited(field, ref reader, out value);
        }

        if (!TryReadBits(expected, ref reader, out var bits))
        {
            return Fail(field, "truncated value");
        }

        value = ScalarValue(field, bits);
        return true;
    }

    private static bool TryReadBits(ProtoWireType wireType, ref ProtoWireReader reader, out ulong bits)
    {
        switch (wireType)
        {
            case ProtoWireType.Fixed32:
                var read = reader.TryReadFixed32(out var small);
                bits = small;
                return read;
            case ProtoWireType.Fixed64:
                return reader.TryReadFixed64(out bits);
            default:
                return reader.TryReadVarint(out bits);
        }
    }

    private bool ReadLengthDelimited(ProtoField field, ref ProtoWireReader reader, out JsonNode? value)
    {
        value = null;
        if (!reader.TryReadLengthDelimited(out var bytes))
        {
            return Fail(field, "truncated value");
        }

        if (field.Kind != ProtoValueKind.Message)
        {
            value = JsonValue.Create(Encoding.Latin1.GetString(bytes));
            return true;
        }

        value = DecodeMessage(field.Message!, bytes);
        return Error is null;
    }

    private static JsonValue ScalarValue(ProtoField field, ulong bits) => field.Kind switch
    {
        ProtoValueKind.Bool => JsonValue.Create(bits != 0),
        ProtoValueKind.Enum => field.Enum!.NameOf((int)bits) is { } name ? JsonValue.Create(name) : JsonValue.Create((double)(int)bits),
        _ => JsonValue.Create(ProtoScalarCodec.NumberFromBits(field.Kind, bits)),
    };

    private bool ReadMapEntry(ProtoField field, ProtoWireType wireType, ref ProtoWireReader reader, JsonObject table)
    {
        if (wireType != ProtoWireType.LengthDelimited || !reader.TryReadLengthDelimited(out var bytes))
        {
            return Fail(field, "invalid map entry");
        }

        var entry = field.Message!;
        if (DecodeMessage(entry, bytes) is not JsonObject decoded)
        {
            return false;
        }

        var valueField = entry.FieldNumbered(2)!;
        var value = decoded["value"] ?? ProtoDefaults.ValueFor(valueField) ?? DecodeMessage(valueField.Message!, []);
        decoded.Remove("value");
        var map = table[field.Name] as JsonObject ?? [];
        table[field.Name] = map;
        map[KeyText(decoded["key"] ?? ProtoDefaults.ValueFor(entry.FieldNumbered(1)!))] = value;
        return true;
    }

    private static string KeyText(JsonNode? key) => key switch
    {
        JsonValue scalar when scalar.TryGetValue<bool>(out var flag) => flag ? "true" : "false",
        JsonValue scalar when scalar.TryGetValue<string>(out var text) => text,
        JsonValue scalar => LuaNumberText.Format(ProtoLuaValues.NumberOf(scalar)),
        _ => "",
    };

    private static void ShapeMaps(ProtoMessage message, JsonObject table)
    {
        foreach (var field in message.Fields)
        {
            if (field.IsMap && ProtoScalarTypes.IsIntegral(field.Message!.FieldNumbered(1)!.Kind) && table[field.Name] is JsonObject map)
            {
                table[field.Name] = ProtoMapShape.Shape(map);
            }
        }
    }

    private JsonNode? TimestampText(JsonObject table)
    {
        var seconds = table["seconds"] is JsonValue value ? ProtoLuaValues.NumberOf(value) : 0;
        return LuaDateText.Format(seconds) is { } text ? JsonValue.Create(text) : Fail(table, "timestamp out of range");
    }

    private JsonNode? Fail(object subject, string error)
    {
        Error ??= subject switch
        {
            ProtoMessage message => $"{error} in '{message.FullName}'",
            ProtoField field => $"{error} for field '{field.Name}'",
            _ => error,
        };
        return null;
    }

    private bool Fail(ProtoField field, string error)
    {
        Fail((object)field, error);
        return false;
    }
}
