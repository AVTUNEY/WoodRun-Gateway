using System.Globalization;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Templates;

internal sealed class TemplateEnvironment(PluginContext context)
{
    private static readonly LuaTable _string = new(static key => key switch
    {
        "lower" => Function(static arguments => Text(arguments, 0).ToLowerInvariant()),
        "upper" => Function(static arguments => Text(arguments, 0).ToUpperInvariant()),
        "len" => Function(static arguments => (double)Text(arguments, 0).Length),
        _ => null,
    });

    private readonly Dictionary<string, object?> _loaded = new(StringComparer.Ordinal);

    public object? Lookup(string name)
    {
        if (_loaded.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var value = Load(name);
        _loaded[name] = value;
        return value;
    }

    private object? Load(string name) => name switch
    {
        "headers" => Headers(),
        "query_params" => Query(),
        "uri_captures" => Captures(),
        "shared" => new LuaTable(key => key is string text && context.Shared.TryGetValue(text, out var value) ? Convert(value) : null),
        "type" => Function(static arguments => LuaValues.TypeName(arguments.Count > 0 ? arguments[0] : null)),
        "tostring" => Function(static arguments => LuaValues.ToText(arguments.Count > 0 ? arguments[0] : null)),
        "tonumber" => Function(static arguments => arguments.Count > 0 && double.TryParse(LuaValues.ToText(arguments[0]), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null),
        "string" => _string,
        _ => null,
    };

    private LuaTable Headers()
    {
        var headers = context.Request.Headers.ToDictionary(
            static pair => pair.Key,
            static pair => pair.Value.Count == 1 ? pair.Value[0] : (object?)LuaTable.Of([.. pair.Value.Select(static value => (object?)value)]),
            StringComparer.OrdinalIgnoreCase);
        return new LuaTable(key => key is string name ? headers.GetValueOrDefault(name.Replace('_', '-')) : null);
    }

    private LuaTable Query()
    {
        var query = context.Request.GetQuery();
        return new LuaTable(key =>
        {
            if (key is not string name || query.Get(name) is { IsMissing: true })
            {
                return null;
            }

            var values = query.Get(name).Values.Select(static value => value is null ? (object)true : value).ToList();
            return values.Count == 1 ? values[0] : LuaTable.Of(values);
        });
    }

    private LuaTable Captures()
    {
        var captures = context.UriCaptures ?? new Dictionary<string, string>();
        return new LuaTable(key => key switch
        {
            string name => captures.GetValueOrDefault(name),
            double index => captures.GetValueOrDefault(LuaValues.ToText(index)),
            _ => null,
        });
    }

    private static object? Convert(object? value) => value switch
    {
        null or string or double or bool => value,
        IReadOnlyList<string> list => LuaTable.Of([.. list.Select(static item => (object?)item)]),
        _ => value.ToString(),
    };

    private static Func<IReadOnlyList<object?>, object?> Function(Func<IReadOnlyList<object?>, object?> body) => body;

    private static string Text(IReadOnlyList<object?> arguments, int index) =>
        arguments.Count > index && arguments[index] is string or double ? LuaValues.ToText(arguments[index]) : throw new InvalidOperationException("bad argument #1 (string expected)");
}
