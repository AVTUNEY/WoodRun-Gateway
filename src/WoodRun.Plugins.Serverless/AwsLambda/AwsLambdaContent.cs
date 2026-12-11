using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed record AwsLambdaContent(AwsLambdaContentKind Kind, byte[]? Text, JsonNode? Json)
{
    public static AwsLambdaContent Nil { get; } = new(AwsLambdaContentKind.Nil, null, null);

    public static AwsLambdaContent FromText(byte[] text) => new(AwsLambdaContentKind.Text, text, null);

    public static AwsLambdaContent FromBody(byte[]? body, string? contentType)
    {
        if (body is null)
        {
            return Nil;
        }

        if (!AwsLambdaJson.IsJsonContentType(contentType) || AwsLambdaJson.Decode(body) is not { Success: true } decoded)
        {
            return FromText(body);
        }

        return decoded.Value switch
        {
            JsonObject or JsonArray => new AwsLambdaContent(AwsLambdaContentKind.Table, null, decoded.Value),
            JsonValue value when value.GetValueKind() == JsonValueKind.String => FromText(Encoding.UTF8.GetBytes(value.GetValue<string>())),
            JsonValue { } value when value.GetValueKind() == JsonValueKind.False => new AwsLambdaContent(AwsLambdaContentKind.Text, body, null),
            _ => new AwsLambdaContent(AwsLambdaContentKind.Scalar, null, decoded.Value),
        };
    }
}
