namespace WoodRun.Admin.Arguments;

internal static class ArgumentCombiner
{
    public static LuaTable Combine(IEnumerable<LuaTable> arguments)
    {
        var combined = new LuaTable();
        foreach (var argument in arguments)
        {
            CombineInto(combined, argument);
        }

        return combined;
    }

    private static void CombineInto(LuaTable target, object argument)
    {
        if (argument is not LuaTable table)
        {
            target.Append(argument);
            return;
        }

        foreach (var (key, value) in table.Entries.ToList())
        {
            switch (target[key])
            {
                case null:
                    target[key] = value;
                    break;
                case LuaTable existing:
                    CombineInto(existing, value);
                    break;
                case var existing:
                    var merged = new LuaTable();
                    merged.Append(existing);
                    target[key] = merged;
                    CombineInto(merged, value);
                    break;
            }
        }
    }
}
