using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoEncoder
{
    public const string TimestampType = ".google.protobuf.Timestamp";

    public string? Error { get; private set; }

    public byte[]? Encode(ProtoMessage message, JsonNode? table)
    {
        if (table is not (JsonObject or JsonArray))
        {
            Fail($"table expected, got {ProtoLuaValues.TypeName(table)}");
            return null;
        }

        var writer = new ProtoWireWriter();
        return WriteMessage(message, table, writer) ? writer.Written.ToArray() : null;
    }

    private bool WriteMessage(ProtoMessage message, JsonNode? table, ProtoWireWriter writer)
    {
        if (table is JsonArray)
        {
            return true;
        }

        if (table is not JsonObject members)
        {
            return Fail($"table expected for type '{message.FullName}', got {ProtoLuaValues.TypeName(table)}");
        }

        foreach (var (key, value) in members)
        {
            if (message.FieldNamed(key) is { } field && !WriteField(message, field, value, writer))
            {
                return false;
            }
        }

        return true;
    }

    private bool WriteField(ProtoMessage message, ProtoField field, JsonNode? value, ProtoWireWriter writer)
    {
        if (field.IsMap)
        {
            return WriteMap(field, value, writer);
        }

        if (field.IsRepeated)
        {
            return WriteRepeated(field, value, writer);
        }

        if (field.Kind == ProtoValueKind.Message)
        {
            return WriteNested(field, value, writer);
        }

        var skipDefault = message.IsProto3 && field.Label == ProtoLabel.Implicit && field.OneofName is null;
        return WriteScalar(field, value, writer, skipDefault);
    }

    private bool WriteNested(ProtoField field, JsonNode? value, ProtoWireWriter writer)
    {
        var message = field.Message!;
        if (message.FullName == TimestampType)
        {
            if (!TryTimestampTable(value, out var table))
            {
                return false;
            }

            value = table;
        }

        var nested = new ProtoWireWriter();
        if (!WriteMessage(message, value, nested))
        {
            return false;
        }

        writer.WriteTag(field.Number, ProtoWireType.LengthDelimited);
        writer.WriteLengthDelimited(nested.Written);
        return true;
    }

    private bool TryTimestampTable(JsonNode? value, out JsonObject table)
    {
        table = [];
        if (!ProtoLuaValues.TryText(value, out var text))
        {
            return Fail($"expected time string, got ({ProtoLuaValues.TypeName(value)})");
        }

        if (!LuaDateText.TryParse(text, out var seconds, out var microseconds))
        {
            return Fail($"invalid date '{text}'");
        }

        table["seconds"] = seconds;
        table["nanos"] = microseconds * 1000.0;
        return true;
    }

    private bool WriteScalar(ProtoField field, JsonNode? value, ProtoWireWriter writer, bool skipDefault)
    {
        if (!TryScalar(field, value, out var bits, out var bytes))
        {
            return false;
        }

        if (skipDefault && bits == 0 && bytes is not { Length: > 0 })
        {
            return true;
        }

        writer.WriteTag(field.Number, ProtoScalarCodec.WireTypeOf(field.Kind));
        ProtoScalarCodec.WriteValue(writer, field.Kind, bits, bytes);
        return true;
    }

    private bool TryScalar(ProtoField field, JsonNode? value, out ulong bits, out byte[]? bytes)
    {
        bits = 0;
        bytes = null;
        switch (field.Kind)
        {
            case ProtoValueKind.Bool:
                bits = ProtoLuaValues.IsTruthy(value) ? 1UL : 0UL;
                return true;
            case ProtoValueKind.String or ProtoValueKind.Bytes:
                var isText = ProtoLuaValues.TryBytes(value, out var text);
                bytes = text;
                return isText || Mismatch(field, "string", value);
            case ProtoValueKind.Double or ProtoValueKind.Float:
                var isNumber = ProtoLuaValues.TryNumber(value, out var number);
                bits = ProtoScalarCodec.FloatBits(field.Kind, number);
                return isNumber || Mismatch(field, "number", value);
            default:
                var isInteger = TryInteger(field, value, out var integer);
                bits = ProtoScalarCodec.IntegerBits(field.Kind, integer);
                return isInteger;
        }
    }

    private bool TryInteger(ProtoField field, JsonNode? value, out long integer)
    {
        if (field.Kind == ProtoValueKind.Enum && ProtoLuaValues.TryText(value, out var name) && field.Enum!.TryGetNumber(name, out var number))
        {
            integer = number;
            return true;
        }

        if (ProtoLuaValues.TryInteger(value, out integer))
        {
            return true;
        }

        return field.Kind == ProtoValueKind.Enum && ProtoLuaValues.TryText(value, out var unknown)
            ? Fail($"can not encode unknown enum '{unknown}' at field '{field.Name}'")
            : Mismatch(field, "number/string", value);
    }

    private bool WriteRepeated(ProtoField field, JsonNode? value, ProtoWireWriter writer)
    {
        if (value is JsonObject)
        {
            return true;
        }

        if (value is not JsonArray items)
        {
            return Mismatch(field, "table", value);
        }

        return field.Packed == true && items.Count > 0 ? WritePacked(field, items, writer) : WriteEach(field, items, writer);
    }

    private bool WriteEach(ProtoField field, JsonArray items, ProtoWireWriter writer)
    {
        foreach (var item in items)
        {
            var written = field.Kind == ProtoValueKind.Message ? WriteNested(field, item, writer) : WriteScalar(field, item, writer, skipDefault: false);
            if (!written)
            {
                return false;
            }
        }

        return true;
    }

    private bool WritePacked(ProtoField field, JsonArray items, ProtoWireWriter writer)
    {
        var packed = new ProtoWireWriter();
        foreach (var item in items)
        {
            if (!TryScalar(field, item, out var bits, out var bytes))
            {
                return false;
            }

            ProtoScalarCodec.WriteValue(packed, field.Kind, bits, bytes);
        }

        writer.WriteTag(field.Number, ProtoWireType.LengthDelimited);
        writer.WriteLengthDelimited(packed.Written);
        return true;
    }

    private bool WriteMap(ProtoField field, JsonNode? value, ProtoWireWriter writer)
    {
        switch (value)
        {
            case JsonObject entries:
                foreach (var (key, item) in entries)
                {
                    if (!WriteEntry(field, JsonValue.Create(key), item, writer))
                    {
                        return false;
                    }
                }

                return true;
            case JsonArray items:
                for (var index = 0; index < items.Count; index++)
                {
                    if (!WriteEntry(field, JsonValue.Create(index + 1.0), items[index], writer))
                    {
                        return false;
                    }
                }

                return true;
            default:
                return Mismatch(field, "table", value);
        }
    }

    private bool WriteEntry(ProtoField field, JsonNode key, JsonNode? value, ProtoWireWriter writer)
    {
        var entry = field.Message!;
        var nested = new ProtoWireWriter();
        if (!WriteField(entry, entry.FieldNumbered(1)!, key, nested) || !WriteField(entry, entry.FieldNumbered(2)!, value, nested))
        {
            return false;
        }

        writer.WriteTag(field.Number, ProtoWireType.LengthDelimited);
        writer.WriteLengthDelimited(nested.Written);
        return true;
    }

    private bool Mismatch(ProtoField field, string expected, JsonNode? value) =>
        Fail($"{expected} expected for field '{field.Name}', got {ProtoLuaValues.TypeName(value)}");

    private bool Fail(string error)
    {
        Error ??= error;
        return false;
    }
}
