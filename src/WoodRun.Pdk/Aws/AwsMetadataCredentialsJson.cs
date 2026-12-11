using System.Globalization;
using System.Text.Json;

namespace WoodRun.Pdk.Aws;

internal static class AwsMetadataCredentialsJson
{
    public static AwsCredentials? Read(byte[] body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || Text(root, "AccessKeyId") is not { } accessKey)
        {
            return null;
        }

        var expiration = Text(root, "Expiration") is { } text
            ? DateTimeOffset.Parse(text, CultureInfo.InvariantCulture)
            : throw new FormatException("expected expireTime to be a number (unix epoch based), or string (valid rfc 3339)");
        return new AwsCredentials(accessKey, Text(root, "SecretAccessKey"), Text(root, "Token"), expiration);
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
