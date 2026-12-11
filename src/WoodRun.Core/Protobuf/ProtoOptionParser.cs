using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal static class ProtoOptionParser
{
    public static void Statement(ProtoTokenCursor cursor, JsonObject options)
    {
        var name = OptionName(cursor);
        cursor.Expect('=');
        var value = Constant(cursor);
        options[name] = value;
        if (value is not JsonObject)
        {
            cursor.Expect(';');
            return;
        }

        cursor.TryConsume(';');
    }

    public static void FieldOptions(ProtoTokenCursor cursor, JsonObject options)
    {
        if (!cursor.TryConsume('['))
        {
            return;
        }

        do
        {
            var name = OptionName(cursor);
            cursor.Expect('=');
            options[name] = Constant(cursor);
        }
        while (cursor.TryConsume(','));

        cursor.Expect(']');
    }

    private static string OptionName(ProtoTokenCursor cursor)
    {
        var name = new StringBuilder();
        do
        {
            name.Append(name.Length > 0 ? "." : "");
            if (cursor.TryConsume('('))
            {
                name.Append(cursor.FullIdentifier().TrimStart('.'));
                cursor.Expect(')');
            }
            else
            {
                name.Append(cursor.Identifier());
            }
        }
        while (cursor.TryConsume('.'));

        return name.ToString();
    }

    public static JsonNode? Constant(ProtoTokenCursor cursor)
    {
        if (cursor.TryConsume('{'))
        {
            return Aggregate(cursor, '}');
        }

        if (cursor.Current.Kind == ProtoTokenKind.String)
        {
            return JsonValue.Create(cursor.QuotedString());
        }

        var sign = cursor.TryConsume('-') ? -1 : cursor.TryConsume('+') ? 1 : 0;
        if (cursor.Current.Kind == ProtoTokenKind.Number)
        {
            return JsonValue.Create((sign == -1 ? -1 : 1) * Number(cursor, cursor.Next().Text));
        }

        var word = cursor.FullIdentifier();
        return word switch
        {
            "true" when sign == 0 => JsonValue.Create(true),
            "false" when sign == 0 => JsonValue.Create(false),
            "inf" => JsonValue.Create(sign == -1 ? double.NegativeInfinity : double.PositiveInfinity),
            "nan" => JsonValue.Create(double.NaN),
            _ => JsonValue.Create(word),
        };
    }

    private static double Number(ProtoTokenCursor cursor, string text)
    {
        if (ProtoTokenCursor.TryParseInteger(text, out var integer))
        {
            return integer;
        }

        var trimmed = text.TrimEnd('f', 'F');
        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw cursor.Error("number expected");
    }

    private static JsonObject Aggregate(ProtoTokenCursor cursor, char close)
    {
        var table = new JsonObject();
        while (!cursor.TryConsume(close))
        {
            if (cursor.AtEnd)
            {
                throw cursor.Error($"'{close}' expected");
            }

            var key = AggregateKey(cursor);
            var hasColon = cursor.TryConsume(':');
            table[key] = AggregateValue(cursor, hasColon);
            _ = cursor.TryConsume(',') || cursor.TryConsume(';');
        }

        return table;
    }

    private static string AggregateKey(ProtoTokenCursor cursor)
    {
        if (!cursor.TryConsume('['))
        {
            return cursor.Identifier();
        }

        var name = new StringBuilder();
        while (!cursor.TryConsume(']'))
        {
            name.Append(cursor.Next().Text);
        }

        return name.ToString();
    }

    private static JsonNode? AggregateValue(ProtoTokenCursor cursor, bool hasColon)
    {
        if (cursor.TryConsume('{'))
        {
            return Aggregate(cursor, '}');
        }

        if (cursor.TryConsume('<'))
        {
            return Aggregate(cursor, '>');
        }

        if (hasColon && cursor.TryConsume('['))
        {
            var list = new JsonArray();
            while (!cursor.TryConsume(']'))
            {
                list.Add(cursor.Current.IsSymbol('<') ? AggregateValue(cursor, hasColon: false) : Constant(cursor));
                cursor.TryConsume(',');
            }

            return list;
        }

        return hasColon ? Constant(cursor) : throw cursor.Error("':' expected");
    }
}
