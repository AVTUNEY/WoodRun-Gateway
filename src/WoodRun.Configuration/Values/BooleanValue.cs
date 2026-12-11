namespace WoodRun.Configuration;

public sealed record BooleanValue(bool Value) : ConfigurationValue
{
    private const string TrueText = "true";
    private const string FalseText = "false";

    public override string ToDisplayString() => Value ? TrueText : FalseText;
}
