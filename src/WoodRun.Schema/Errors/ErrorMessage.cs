namespace WoodRun.Schema.Errors;

public sealed class ErrorMessage(string text) : ErrorValue
{
    public string Text { get; } = text;

    public override string ToString() => Text;
}
