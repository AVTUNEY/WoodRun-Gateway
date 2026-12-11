using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Clustering.Hashing;

internal sealed class SortedText
{
    private const int CompactionThreshold = 1000000;
    private const string Null = "/null/";
    private const string EmptyTable = "{}";
    private const int UnrolledArrayLength = 5;

    private readonly List<byte> _buffer = [];

    public byte[] ToArray() => [.. _buffer];

    [SuppressMessage("Security", "CA5351", Justification = "The configuration hash is an MD5 digest by contract; it detects changes and protects nothing.")]
    public void Append(JsonNode? value)
    {
        if (_buffer.Count > CompactionThreshold)
        {
            var digest = MD5.HashData(CollectionsMarshalBytes());
            _buffer.Clear();
            _buffer.AddRange(digest);
        }

        switch (value)
        {
            case null:
                Put(Null);
                break;
            case JsonObject { Count: 0 } or JsonArray { Count: 0 }:
                Put(EmptyTable);
                break;
            case JsonArray array:
                AppendArray(array);
                break;
            case JsonObject table:
                AppendTable(table);
                break;
            case JsonValue scalar:
                AppendScalar(scalar);
                break;
        }
    }

    private void AppendArray(JsonArray array)
    {
        if (array.Count <= UnrolledArrayLength)
        {
            for (var index = 0; index < array.Count; index++)
            {
                if (index > 0)
                {
                    Put(";");
                }

                Append(array[index]);
            }

            return;
        }

        foreach (var item in array)
        {
            Append(item);
            Put(";");
        }
    }

    private void AppendTable(JsonObject table)
    {
        foreach (var key in table.Select(static entry => entry.Key).OrderBy(static key => key, StringComparer.Ordinal))
        {
            Put(key);
            Put(":");
            Append(table[key]);
            Put(";");
        }
    }

    private void AppendScalar(JsonValue scalar)
    {
        switch (scalar.GetValueKind())
        {
            case JsonValueKind.String:
                Put(scalar.GetValue<string>());
                break;
            case JsonValueKind.Number:
                Put(LuaNumberText.Format(double.Parse(scalar.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture)));
                break;
            case JsonValueKind.True:
                Put("true");
                break;
            case JsonValueKind.False:
                Put("false");
                break;
            default:
                Put(Null);
                break;
        }
    }

    private void Put(string text) => _buffer.AddRange(Encoding.UTF8.GetBytes(text));

    private byte[] CollectionsMarshalBytes() => [.. _buffer];
}
