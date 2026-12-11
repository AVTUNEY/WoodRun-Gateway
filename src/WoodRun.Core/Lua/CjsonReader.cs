using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Core.Lua;

internal ref struct CjsonReader(ReadOnlySpan<byte> json)
{
    private const int MaximumDepth = 1000;
    private const string WideEncoding = "JSON parser does not support UTF-16 or UTF-32";

    private readonly ReadOnlySpan<byte> _json = json;
    private CjsonTokenizer _tokenizer = new(json);
    private int _depth;
    private string? _error;

    public CjsonDecodeResult Read()
    {
        if (_json.Length >= 2 && (_json[0] == 0 || _json[1] == 0))
        {
            return new CjsonDecodeResult(null, WideEncoding);
        }

        var value = ReadValue(_tokenizer.Next());
        if (_error is null)
        {
            var end = _tokenizer.Next();
            if (end.Type != CjsonTokenType.End)
            {
                Fail("the end", end);
            }
        }

        return _error is null ? new CjsonDecodeResult(value, null) : new CjsonDecodeResult(null, _error);
    }

    private JsonNode? ReadValue(CjsonToken token)
    {
        switch (token.Type)
        {
            case CjsonTokenType.String:
                return JsonValue.Create(token.Text);
            case CjsonTokenType.Number:
                return JsonValue.Create(token.Number);
            case CjsonTokenType.Boolean:
                return JsonValue.Create(token.Boolean);
            case CjsonTokenType.ObjectBegin:
                return ReadObject();
            case CjsonTokenType.ArrayBegin:
                return ReadArray();
            case CjsonTokenType.Null:
                return null;
            default:
                Fail("value", token);
                return null;
        }
    }

    private JsonObject? ReadObject()
    {
        var table = new JsonObject();
        if (!Descend())
        {
            return null;
        }

        var token = _tokenizer.Next();
        if (token.Type == CjsonTokenType.ObjectEnd)
        {
            _depth--;
            return table;
        }

        while (true)
        {
            if (!ReadMember(table, token))
            {
                return null;
            }

            token = _tokenizer.Next();
            if (token.Type == CjsonTokenType.ObjectEnd)
            {
                _depth--;
                return table;
            }

            if (token.Type != CjsonTokenType.Comma)
            {
                return Fail<JsonObject>("comma or object end", token);
            }

            token = _tokenizer.Next();
        }
    }

    private bool ReadMember(JsonObject table, CjsonToken key)
    {
        if (key.Type != CjsonTokenType.String)
        {
            Fail("object key string", key);
            return false;
        }

        var colon = _tokenizer.Next();
        if (colon.Type != CjsonTokenType.Colon)
        {
            Fail("colon", colon);
            return false;
        }

        var value = ReadValue(_tokenizer.Next());
        if (_error is not null)
        {
            return false;
        }

        table[key.Text!] = value;
        return true;
    }

    private JsonArray? ReadArray()
    {
        var array = new JsonArray();
        if (!Descend())
        {
            return null;
        }

        var token = _tokenizer.Next();
        if (token.Type == CjsonTokenType.ArrayEnd)
        {
            _depth--;
            return array;
        }

        while (true)
        {
            var value = ReadValue(token);
            if (_error is not null)
            {
                return null;
            }

            array.Add(value);
            token = _tokenizer.Next();
            if (token.Type == CjsonTokenType.ArrayEnd)
            {
                _depth--;
                return array;
            }

            if (token.Type != CjsonTokenType.Comma)
            {
                return Fail<JsonArray>("comma or array end", token);
            }

            token = _tokenizer.Next();
        }
    }

    private bool Descend()
    {
        _depth++;
        if (_depth <= MaximumDepth)
        {
            return true;
        }

        _error = string.Create(CultureInfo.InvariantCulture, $"Found too many nested data structures ({_depth}) at character {_tokenizer.Position}");
        return false;
    }

    private T? Fail<T>(string expected, CjsonToken token)
        where T : class
    {
        Fail(expected, token);
        return null;
    }

    private void Fail(string expected, CjsonToken token) =>
        _error ??= string.Create(CultureInfo.InvariantCulture, $"Expected {expected} but found {token.Found} at character {token.Index + 1}");
}
