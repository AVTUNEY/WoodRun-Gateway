using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal sealed class CheckProjection
{
    public JsonObject Values { get; } = [];

    public List<string> Missing { get; } = [];

    public bool AllAbsent { get; private set; } = true;

    public bool HasInvalidFields { get; private set; }

    public void AddAbsent(string name, bool isDemanded)
    {
        if (isDemanded)
        {
            Missing.Add(name);
        }
    }

    public void Add(string name, FieldValue value, bool hasErrors)
    {
        AllAbsent &= !value.IsPresent;
        HasInvalidFields |= hasErrors;
        FieldPath.Set(Values, name, value.IsPresent ? FieldValue.Of(JsonTree.Detached(value.Node)) : value);
    }
}
