namespace WoodRun.Admin.Arguments;

internal static class RawArguments
{
    public static List<KeyValuePair<string, object>> Parse(string? encoded)
    {
        var arguments = new List<KeyValuePair<string, object>>();
        foreach (var pair in (encoded ?? "").TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var name = Unescape(separator < 0 ? pair : pair[..separator]);
            object value = separator < 0 ? true : Unescape(pair[(separator + 1)..]);
            if (name.Length > 0)
            {
                Add(arguments, name, value);
            }
        }

        return arguments;
    }

    public static string? FirstString(IEnumerable<KeyValuePair<string, object>> arguments, string name) =>
        arguments.Where(argument => argument.Key == name).Select(static argument => argument.Value switch
        {
            string text => text,
            LuaTable table => table[1] as string,
            _ => null,
        }).FirstOrDefault();

    private static void Add(List<KeyValuePair<string, object>> arguments, string name, object value)
    {
        var existing = arguments.FindIndex(argument => argument.Key == name);
        if (existing < 0)
        {
            arguments.Add(new(name, value));
            return;
        }

        if (arguments[existing].Value is not LuaTable values)
        {
            values = new LuaTable();
            values.Append(arguments[existing].Value);
            arguments[existing] = new(name, values);
        }

        values.Append(value);
    }

    private static string Unescape(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));
}
