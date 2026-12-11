using WoodRun.Core;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OtlpResource
{
    private readonly Dictionary<string, (string Literal, LuaTemplate? Template)> _attributes = new(StringComparer.Ordinal);
    private readonly byte[] _fallback;
    private readonly bool _dynamic;

    public OtlpResource(OpenTelemetryConfig config, string nodeId, bool templates)
    {
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["service.name"] = "woodrun",
            ["service.instance.id"] = nodeId,
            ["service.version"] = ProductVersion.Current,
        };
        foreach (var (name, value) in config.ResourceAttributes ?? new Dictionary<string, string>())
        {
            attributes[name] = value;
        }

        foreach (var (name, value) in attributes)
        {
            var template = templates && value.Contains("$(", StringComparison.Ordinal) ? Compile(value) : null;
            _attributes.Add(name, (value, template));
        }

        _dynamic = _attributes.Values.Any(static entry => entry.Template is not null);
        _fallback = Encode(null);
    }

    public byte[] For(PluginContext context, Pdk.Tracing.PropagationLog log)
    {
        if (!_dynamic)
        {
            return _fallback;
        }

        try
        {
            return Encode(new TemplateEnvironment(context));
        }
        catch (InvalidOperationException exception)
        {
            log.Warn(exception.Message);
            return _fallback;
        }
    }

    private static LuaTemplate? Compile(string value)
    {
        try
        {
            return LuaTemplate.Compile(value);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private byte[] Encode(TemplateEnvironment? environment)
    {
        var resource = new OtlpMessage();
        var attributes = new OtlpAttributes();
        foreach (var (key, (literal, template)) in _attributes)
        {
            var value = environment is null ? literal : template?.Render(environment) ?? literal;
            attributes.Write(resource, 1, new(key, value, 0));
        }

        return resource.Bytes();
    }
}
