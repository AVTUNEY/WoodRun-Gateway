namespace WoodRun.Schema.EntityChecks;

internal sealed record EntityCheckOutcome(bool IsValid, string? Detail, string? CustomError)
{
    public static EntityCheckOutcome Ok { get; } = new(true, null, null);

    public static EntityCheckOutcome Fail(string? detail, string? customError = null) => new(false, detail, customError);
}
