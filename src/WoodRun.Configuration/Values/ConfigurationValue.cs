namespace WoodRun.Configuration;

public abstract record ConfigurationValue
{
    public static implicit operator ConfigurationValue(string value) => new StringValue(value);

    public static implicit operator ConfigurationValue(double value) => new NumberValue(value);

    public static implicit operator ConfigurationValue(bool value) => new BooleanValue(value);

    public abstract string ToDisplayString();
}
