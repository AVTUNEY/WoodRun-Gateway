using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2Parameters(JsonObject values)
{
    private const string NullText = "userdata: NULL";
    private const string TableText = "table";

    public JsonObject Values => values;

    public static async ValueTask<OAuth2Parameters> ReadAsync(PluginContext context)
    {
        var values = LuaArgs.ToJson(context.Request.GetQuery());
        if (context.Request.Method is "POST" or "PUT" or "PATCH" && (await context.Request.GetBodyAsync()).AsObject is { } body)
        {
            foreach (var (name, value) in body)
            {
                values[name] = value?.DeepClone();
            }
        }

        return new OAuth2Parameters(values);
    }

    public bool IsPresent(string name) => values.ContainsKey(name);

    public bool IsTruthy(string name) =>
        values.TryGetPropertyValue(name, out var value) && !(value is JsonValue flag && flag.GetValueKind() == JsonValueKind.False);

    public JsonNode? Node(string name) => values.TryGetPropertyValue(name, out var value) ? value : null;

    public string? Text(string name) =>
        values.TryGetPropertyValue(name, out var value) && value is JsonValue text && text.GetValueKind() == JsonValueKind.String ? text.GetValue<string>() : null;

    public string? Coerced(string name) => values.TryGetPropertyValue(name, out var value) && value is JsonValue scalar
        ? scalar.GetValueKind() switch
        {
            JsonValueKind.String => scalar.GetValue<string>(),
            JsonValueKind.Number => OAuth2Nodes.NumberText(scalar),
            _ => null,
        }
        : null;

    public void CopyTo(JsonObject target, string name)
    {
        if (values.TryGetPropertyValue(name, out var value))
        {
            target[name] = value?.DeepClone();
        }
    }

    public bool IsBlank(string name) => !IsTruthy(name) || OAuth2LuaText.Strip(Describe(name)).Length == 0;

    public bool IsString(string name) => Text(name) is not null;

    private string? Describe(string name)
    {
        if (!values.TryGetPropertyValue(name, out var value))
        {
            return null;
        }

        return value switch
        {
            null => NullText,
            JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String => scalar.GetValue<string>(),
            JsonValue scalar when scalar.GetValueKind() == JsonValueKind.Number => OAuth2Nodes.NumberText(scalar),
            JsonValue scalar => scalar.GetValueKind() == JsonValueKind.True ? "true" : "false",
            _ => TableText,
        };
    }
}
