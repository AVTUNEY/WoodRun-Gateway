namespace WoodRun.Schema.Engine;

internal readonly record struct ValidatorOutcome(bool IsValid, string? Message)
{
    public static ValidatorOutcome Ok { get; } = new(true, null);

    public static ValidatorOutcome Fail(string? message = null) => new(false, message);

    public static ValidatorOutcome When(bool isValid, string? message = null) => isValid ? Ok : Fail(message);
}
