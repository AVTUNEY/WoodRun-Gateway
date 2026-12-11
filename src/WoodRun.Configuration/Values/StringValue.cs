namespace WoodRun.Configuration;

public sealed record StringValue(string Value) : ConfigurationValue
{
    public override string ToDisplayString() => Value;
}
