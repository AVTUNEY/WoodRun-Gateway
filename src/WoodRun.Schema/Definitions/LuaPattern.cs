using System.Text.RegularExpressions;

namespace WoodRun.Schema.Definitions;

public sealed record LuaPattern(string Source, Regex Regex)
{
    public bool IsFoundIn(string value) => Regex.IsMatch(value);
}
