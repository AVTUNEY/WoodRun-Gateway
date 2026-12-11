using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaProxyResponseReader
{
    private const int MinimumStatus = 100;
    private const int MaximumStatus = 599;
    private const string ContentLengthHeader = "Content-Length";

    public static AwsLambdaProxyResult Extract(AwsLambdaContent content)
    {
        JsonNode? serialized;
        switch (content.Kind)
        {
            case AwsLambdaContentKind.Text:
                var decoded = AwsLambdaJson.Decode(content.Text);
                if (!decoded.Success)
                {
                    return AwsLambdaProxyResult.Fail(decoded.Error!);
                }

                serialized = decoded.Value is JsonValue value && value.GetValueKind() == JsonValueKind.False
                    ? throw new InvalidOperationException("attempt to concatenate a nil value")
                    : decoded.Value;
                break;
            case AwsLambdaContentKind.Table:
                serialized = content.Json;
                break;
            default:
                return AwsLambdaProxyResult.Fail("proxy response must be json format");
        }

        return Validate(serialized) is { } error ? AwsLambdaProxyResult.Fail(error) : AwsLambdaProxyResult.Ok(Build(serialized!));
    }

    private static string? Validate(JsonNode? response)
    {
        if (!IsValidStatus(Field(response, "statusCode")))
        {
            return "statusCode validation failed";
        }

        if (Field(response, "headers") is { Present: true, Value: not (JsonObject or JsonArray) })
        {
            return "headers must be a table";
        }

        if (Field(response, "body") is { Present: true } body && Kind(body.Value) != JsonValueKind.String)
        {
            return "body must be a string";
        }

        return Field(response, "isBase64Encoded") is { Present: true } encoded && Kind(encoded.Value) is not (JsonValueKind.True or JsonValueKind.False)
            ? "isBase64Encoded must be a boolean"
            : null;
    }

    private static bool IsValidStatus((bool Present, JsonNode? Value) status)
    {
        if (!status.Present || Kind(status.Value) == JsonValueKind.False)
        {
            return false;
        }

        var number = Kind(status.Value) switch
        {
            JsonValueKind.String => AwsLambdaLuaNumber.Parse(status.Value!.GetValue<string>()),
            JsonValueKind.Number => (double?)status.Value!.GetValue<double>(),
            _ => throw new InvalidOperationException("attempt to compare number with " + LuaType(status.Value)),
        };
        return number is >= MinimumStatus and <= MaximumStatus;
    }

    private static AwsLambdaProxyResponse Build(JsonNode response)
    {
        var headers = Table(Field(response, "headers").Value) ?? [];
        var body = Field(response, "body").Value is { } text ? Encoding.UTF8.GetBytes(text.GetValue<string>()) : [];
        if (Kind(Field(response, "isBase64Encoded").Value) == JsonValueKind.True)
        {
            body = AwsLambdaBase64.Decode(Encoding.UTF8.GetString(body)) ?? throw new InvalidOperationException("attempt to get length of a nil value");
        }

        AddMultiValueHeaders(headers, Field(response, "multiValueHeaders").Value);
        headers[ContentLengthHeader] = (double)body.Length;
        var statusCode = Field(response, "statusCode").Value!;
        var status = Kind(statusCode) == JsonValueKind.String ? AwsLambdaLuaNumber.Parse(statusCode.GetValue<string>())!.Value : statusCode.GetValue<double>();
        return new AwsLambdaProxyResponse((int)status, headers, body);
    }

    private static void AddMultiValueHeaders(JsonObject headers, JsonNode? multiValueHeaders)
    {
        if (multiValueHeaders is null || Kind(multiValueHeaders) == JsonValueKind.False)
        {
            return;
        }

        foreach (var (name, values) in Table(multiValueHeaders) ?? throw new InvalidOperationException("bad argument #1 to 'pairs' (table expected)"))
        {
            headers[name] = values?.DeepClone();
        }
    }

    private static JsonObject? Table(JsonNode? node) => node switch
    {
        JsonObject table => (JsonObject)table.DeepClone(),
        JsonArray { Count: 0 } => [],
        JsonArray => throw new InvalidOperationException("invalid header name 1: got number, expected string"),
        _ => null,
    };

    private static (bool Present, JsonNode? Value) Field(JsonNode? response, string name) => response switch
    {
        JsonObject table => (table.TryGetPropertyValue(name, out var value), value),
        JsonArray => (false, null),
        JsonValue text when text.GetValueKind() == JsonValueKind.String => (false, null),
        _ => throw new InvalidOperationException("attempt to index a " + LuaType(response) + " value"),
    };

    private static JsonValueKind Kind(JsonNode? node) => node?.GetValueKind() ?? JsonValueKind.Null;

    private static string LuaType(JsonNode? node) => node switch
    {
        JsonObject or JsonArray => "table",
        JsonValue value => value.GetValueKind() switch
        {
            JsonValueKind.Number => "number",
            JsonValueKind.String => "string",
            JsonValueKind.True or JsonValueKind.False => "boolean",
            _ => "userdata",
        },
        _ => "userdata",
    };
}
