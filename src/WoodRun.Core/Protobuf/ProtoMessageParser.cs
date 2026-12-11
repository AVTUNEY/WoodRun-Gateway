using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoMessageParser(ProtoTokenCursor cursor, ProtoFile file)
{
    private const string MapEntrySuffix = "Entry";

    public void Message(string scope)
    {
        var message = new ProtoMessage(scope + "." + cursor.Identifier(), file.IsProto3);
        file.Messages.Add(message);
        cursor.Expect('{');
        while (!cursor.TryConsume('}'))
        {
            if (cursor.AtEnd)
            {
                throw cursor.Error("'}' expected");
            }

            Member(message);
        }
    }

    public void Enum(string scope)
    {
        var enumeration = new ProtoEnum(scope + "." + cursor.Identifier());
        file.Enums.Add(enumeration);
        cursor.Expect('{');
        while (!cursor.TryConsume('}'))
        {
            if (cursor.TryConsume(';'))
            {
                continue;
            }

            if (cursor.TryConsumeWord("option"))
            {
                ProtoOptionParser.Statement(cursor, []);
                continue;
            }

            if (cursor.TryConsumeWord("reserved"))
            {
                cursor.SkipStatement();
                continue;
            }

            var name = cursor.Identifier();
            cursor.Expect('=');
            var number = (int)cursor.Integer();
            ProtoOptionParser.FieldOptions(cursor, []);
            cursor.Expect(';');
            enumeration.Add(name, number);
        }
    }

    public void Extend(string scope)
    {
        _ = cursor.FullIdentifier();
        var discarded = new ProtoMessage(scope, file.IsProto3);
        cursor.Expect('{');
        while (!cursor.TryConsume('}'))
        {
            if (!cursor.TryConsume(';'))
            {
                Field(discarded, LabelOrDefault(), oneof: null, register: false);
            }
        }
    }

    private void Member(ProtoMessage message)
    {
        if (cursor.TryConsume(';'))
        {
            return;
        }

        switch (cursor.Current.Text)
        {
            case "message" when cursor.PeekAhead(1).Kind == ProtoTokenKind.Identifier:
                cursor.Next();
                Message(message.FullName);
                break;
            case "enum" when cursor.PeekAhead(1).Kind == ProtoTokenKind.Identifier:
                cursor.Next();
                Enum(message.FullName);
                break;
            case "extend" when cursor.PeekAhead(1).Kind == ProtoTokenKind.Identifier:
                cursor.Next();
                Extend(message.FullName);
                break;
            case "oneof" when cursor.PeekAhead(2).IsSymbol('{'):
                cursor.Next();
                Oneof(message);
                break;
            case "option":
                cursor.Next();
                ProtoOptionParser.Statement(cursor, []);
                break;
            case "extensions" or "reserved":
                cursor.SkipStatement();
                break;
            default:
                Field(message, LabelOrDefault(), oneof: null, register: true);
                break;
        }
    }

    private ProtoLabel LabelOrDefault()
    {
        foreach (var (word, label) in (ReadOnlySpan<(string, ProtoLabel)>)[("optional", ProtoLabel.Optional), ("required", ProtoLabel.Required), ("repeated", ProtoLabel.Repeated)])
        {
            var next = cursor.PeekAhead(1);
            if (cursor.Current.IsWord(word) && (next.Kind == ProtoTokenKind.Identifier || next.IsSymbol('.')))
            {
                cursor.Next();
                return label;
            }
        }

        return file.IsProto3 ? ProtoLabel.Implicit : ProtoLabel.Optional;
    }

    private void Oneof(ProtoMessage message)
    {
        var name = cursor.Identifier();
        cursor.Expect('{');
        while (!cursor.TryConsume('}'))
        {
            if (cursor.TryConsume(';'))
            {
                continue;
            }

            if (cursor.TryConsumeWord("option"))
            {
                ProtoOptionParser.Statement(cursor, []);
                continue;
            }

            Field(message, file.IsProto3 ? ProtoLabel.Implicit : ProtoLabel.Optional, name, register: true);
        }
    }

    private void Field(ProtoMessage message, ProtoLabel label, string? oneof, bool register)
    {
        if (cursor.Current.IsWord("map") && cursor.PeekAhead(1).IsSymbol('<'))
        {
            cursor.Next();
            MapField(message, register);
            return;
        }

        if (cursor.Current.IsWord("group"))
        {
            throw cursor.Error("groups are not supported");
        }

        var typeName = cursor.FullIdentifier();
        var (name, number, options) = FieldTail();
        var synthetic = file.IsProto3 && label == ProtoLabel.Optional ? "_" + name : null;
        var field = new ProtoField(name, number, label, typeName) { OneofName = oneof ?? synthetic, Packed = PackedOption(options) };
        Add(message, field, register);
    }

    private (string Name, int Number, JsonObject Options) FieldTail()
    {
        var name = cursor.Identifier();
        cursor.Expect('=');
        var number = (int)cursor.Integer();
        var options = new JsonObject();
        ProtoOptionParser.FieldOptions(cursor, options);
        cursor.Expect(';');
        return (name, number, options);
    }

    private void MapField(ProtoMessage message, bool register)
    {
        cursor.Expect('<');
        var keyType = cursor.FullIdentifier();
        cursor.Expect(',');
        var valueType = cursor.FullIdentifier();
        cursor.Expect('>');
        var (name, number, _) = FieldTail();
        var entry = new ProtoMessage(message.FullName + "." + EntryName(name), message.IsProto3) { IsMapEntry = true };
        var entryLabel = message.IsProto3 ? ProtoLabel.Implicit : ProtoLabel.Optional;
        Add(entry, new ProtoField("key", 1, entryLabel, keyType), register);
        Add(entry, new ProtoField("value", 2, entryLabel, valueType), register);
        if (register)
        {
            file.Messages.Add(entry);
        }

        Add(message, new ProtoField(name, number, ProtoLabel.Repeated, entry.FullName), register);
    }

    private void Add(ProtoMessage message, ProtoField field, bool register)
    {
        message.Add(field);
        if (register && field.Kind == ProtoValueKind.Unresolved)
        {
            file.Scopes.Add(new ProtoTypeScope(message.FullName, field, null));
        }
    }

    private static bool? PackedOption(JsonObject options) =>
        options["packed"] is JsonValue packed && packed.TryGetValue<bool>(out var value) ? value : null;

    private static string EntryName(string fieldName)
    {
        var name = new StringBuilder();
        var upper = true;
        foreach (var character in fieldName)
        {
            if (character == '_')
            {
                upper = true;
                continue;
            }

            name.Append(upper ? char.ToUpperInvariant(character) : character);
            upper = false;
        }

        return name.Append(MapEntrySuffix).ToString();
    }
}
