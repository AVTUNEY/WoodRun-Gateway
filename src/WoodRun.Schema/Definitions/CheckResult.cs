using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Definitions;

public sealed record CheckResult
{
    private CheckResult(bool isValid, string? message, ErrorTree? errors)
    {
        IsValid = isValid;
        Message = message;
        Errors = errors;
    }

    public static CheckResult Ok { get; } = new(true, null, null);

    public bool IsValid { get; }

    public string? Message { get; }

    public ErrorTree? Errors { get; }

    public static CheckResult Fail(string? message = null) => new(false, message, null);

    public static CheckResult Fail(ErrorTree errors) => new(false, null, errors);
}
