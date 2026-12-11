using System.Collections.Frozen;
using WoodRun.Configuration.Parsing;
using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Validation;

internal sealed class PropertyTypeCheck : IConfigurationCheck
{
    private const string NilText = "nil";
    private const string On = "on";
    private const string Off = "off";

    private static readonly FrozenSet<string> _requiredNumbers = new[]
    {
        "pg_max_concurrent_queries", "pg_semaphore_timeout", "worker_state_update_frequency", "cluster_data_plane_purge_delay",
        "cluster_max_payload", "upstream_keepalive_pool_size", "upstream_keepalive_max_requests", "upstream_keepalive_idle_timeout",
        "lua_max_req_headers", "lua_max_resp_headers", "lua_max_uri_args", "lua_max_post_args", "tracing_sampling_rate",
    }.ToFrozenSet(StringComparer.Ordinal);

    public void Check(ValidationContext context)
    {
        foreach (var property in context.Values.Keys.Order(StringComparer.Ordinal).ToList())
        {
            var definition = PropertyDefinitions.For(property);
            var raw = context.Values[property];
            var value = ValueParser.Parse(raw, definition.Kind);
            CheckValue(context, property, definition, raw, value);
            context.Values[property] = value;
        }
    }

    private static void CheckValue(ValidationContext context, string property, PropertyDefinition definition, ConfigurationValue? raw, ConfigurationValue? value)
    {
        if (value is not null && !HasExpectedType(definition.Kind, value))
        {
            context.AddError($"{property} is not a {definition.TypeName}: '{value.ToDisplayString()}'");
        }
        else if (!definition.AllowedValues.IsEmpty && !IsAllowed(definition, value))
        {
            var text = value?.ToDisplayString() ?? NilText;
            context.AddError($"{property} has an invalid value: '{text}' ({string.Join(", ", definition.AllowedValues)})");
        }
        else if (value is null && _requiredNumbers.Contains(property))
        {
            context.AddError($"{property} is not a number: '{raw?.ToDisplayString() ?? NilText}'");
        }
    }

    private static bool IsAllowed(PropertyDefinition definition, ConfigurationValue? value) =>
        value is StringValue text && definition.AllowedValues.Contains(text.Value);

    private static bool HasExpectedType(PropertyKind kind, ConfigurationValue value) => kind switch
    {
        PropertyKind.Array => value is ListValue,
        PropertyKind.Number => value is NumberValue,
        PropertyKind.Boolean => value is BooleanValue,
        PropertyKind.NginxBoolean => value is StringValue { Value: On or Off },
        _ => value is StringValue,
    };
}
