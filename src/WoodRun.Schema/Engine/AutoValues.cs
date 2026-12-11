using System.Security.Cryptography;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Engine;

internal static class AutoValues
{
    private const string CreatedAt = "created_at";
    private const string UpdatedAt = "updated_at";
    private const int RandomStringLength = 32;
    private const int RandomByteCount = 24;
    private const double MillisecondsPerSecond = 1000.0;

    public static FieldValue Generate(FieldDefinition field, FieldValue value, ProcessContext context, DateTimeOffset now)
    {
        var isInsertOrUpsert = context is ProcessContext.Insert or ProcessContext.Upsert;
        if (field.Uuid)
        {
            return isInsertOrUpsert && !value.IsPresent ? FieldValue.Of(JsonValue.Create(Guid.NewGuid().ToString())) : value;
        }

        if (field.Type == FieldType.String)
        {
            return isInsertOrUpsert && !value.IsPresent ? FieldValue.Of(JsonValue.Create(RandomString())) : value;
        }

        var stampsCreation = field.Name == CreatedAt && isInsertOrUpsert && value.Node is null;
        var stampsUpdate = field.Name == UpdatedAt && (isInsertOrUpsert || context == ProcessContext.Update);
        return stampsCreation || stampsUpdate ? Timestamp(field, value, now) : value;
    }

    public static string RandomString()
    {
        var encoded = Convert.ToBase64String(RandomNumberGenerator.GetBytes(RandomByteCount));
        return string.Create(RandomStringLength, encoded, static (buffer, source) =>
        {
            for (var index = 0; index < buffer.Length; index++)
            {
                buffer[index] = source[index] switch
                {
                    '/' => (char)RandomNumberGenerator.GetInt32('A', 'Z' + 1),
                    '+' => (char)RandomNumberGenerator.GetInt32('a', 'z' + 1),
                    var character => character,
                };
            }
        });
    }

    private static FieldValue Timestamp(FieldDefinition field, FieldValue value, DateTimeOffset now)
    {
        var milliseconds = now.ToUnixTimeMilliseconds();
        return field.Type switch
        {
            FieldType.Number => FieldValue.Of(JsonValue.Create(milliseconds / MillisecondsPerSecond)),
            FieldType.Integer => FieldValue.Of(JsonValue.Create(Math.Floor(milliseconds / MillisecondsPerSecond))),
            _ => value,
        };
    }
}
