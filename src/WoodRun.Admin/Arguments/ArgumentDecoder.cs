using System.Text.RegularExpressions;

namespace WoodRun.Admin.Arguments;

internal static partial class ArgumentDecoder
{
    private const string NameKey = "name";

    public static LuaTable Decode(IEnumerable<KeyValuePair<string, object>> arguments, bool allowMaps)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var decoded = arguments.Select(argument => DecodeArgument(argument.Key, argument.Value, allowMaps)).ToList();
        return ArgumentCombiner.Combine(decoded);
    }

    public static LuaTable DecodeArgument(string rawName, object value, bool allowMaps)
    {
        if (LeadingOrTrailingDot().IsMatch(rawName))
        {
            var literal = new LuaTable();
            literal.Set(NameKey, value);
            return literal;
        }

        var name = EncodedBrackets().Replace(rawName, "[$1]");
        var names = NameSegments().Matches(name).Select(static match => match.Value).ToList();
        var container = new LuaTable();
        if (names.Count == 0)
        {
            DecodeComplex(name, value, container, allowMaps);
            return container;
        }

        var bucket = container;
        for (var index = 0; index < names.Count; index++)
        {
            if (index == names.Count - 1)
            {
                DecodeComplex(names[index], value, bucket, allowMaps);
            }
            else
            {
                bucket = DecodeComplex(names[index], new LuaTable(), bucket, allowMaps) as LuaTable ?? bucket;
            }
        }

        return container;
    }

    public static (string? Name, List<string> Keys, bool IsMap) SplitNameAndKeys(string nameAndKeys)
    {
        var delimiter = nameAndKeys.Length > 1 ? nameAndKeys.IndexOfAny(['[', '.'], 1) : -1;
        if (delimiter < 0)
        {
            return (null, [], false);
        }

        var keys = new List<string>();
        var isMap = false;
        foreach (Match match in KeySegments().Matches(nameAndKeys[delimiter..]))
        {
            var key = match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value;
            isMap |= !match.Groups[1].Success && key.Length > 0 && LuaNumber.Parse(key) is null;
            keys.Add(key);
        }

        return (nameAndKeys[..delimiter], keys, isMap);
    }

    private static object? DecodeComplex(string name, object value, LuaTable container, bool allowMaps)
    {
        var (parameter, keys, isMap) = SplitNameAndKeys(name);
        if (parameter is null || keys.Count == 0 || (isMap && !allowMaps))
        {
            container[name] = value;
            return value;
        }

        return NestPath(container, [parameter, .. keys], value);
    }

    public static object? NestPath(LuaTable container, IReadOnlyList<string> path, object value)
    {
        for (var index = 0; index < path.Count; index++)
        {
            var segment = path[index];
            var arrayIndex = LuaNumber.Parse(segment);
            var isLast = index == path.Count - 1;
            if (segment.Length == 0 || arrayIndex is not null)
            {
                if (isLast)
                {
                    return SetArrayItem(container, arrayIndex, value);
                }

                container = Descend(container, (int)(arrayIndex ?? 1));
            }
            else if (isLast)
            {
                container[segment] = value;
                return value;
            }
            else
            {
                container = Descend(container, segment);
            }
        }

        return null;
    }

    private static object SetArrayItem(LuaTable container, double? arrayIndex, object value)
    {
        if (arrayIndex is { } position)
        {
            container.Insert((int)position, value);
            return container[(int)position]!;
        }

        if (value is LuaTable values)
        {
            foreach (var item in Enumerable.Range(1, values.Length()))
            {
                container.Insert(item, values[item]!);
            }

            return container;
        }

        container.Append(value);
        return container;
    }

    private static LuaTable Descend(LuaTable container, object key)
    {
        if (container[key] is not null)
        {
            return container;
        }

        var child = new LuaTable();
        container[key] = child;
        return child;
    }

    [GeneratedRegex(@"^\.+|\.$")]
    private static partial Regex LeadingOrTrailingDot();

    [GeneratedRegex("%5B(.*?)%5D", RegexOptions.IgnoreCase)]
    private static partial Regex EncodedBrackets();

    [GeneratedRegex(@"([^.](?:\[[^\]]*\])*)+")]
    private static partial Regex NameSegments();

    [GeneratedRegex(@"\.([^\[\.]+)|\[([^\]]*)\]")]
    private static partial Regex KeySegments();
}
