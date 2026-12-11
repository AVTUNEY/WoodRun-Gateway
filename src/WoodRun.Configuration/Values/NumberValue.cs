using WoodRun.Configuration.Parsing;

namespace WoodRun.Configuration;

public sealed record NumberValue(double Value) : ConfigurationValue
{
    public override string ToDisplayString() => LuaNumber.Format(Value);
}
