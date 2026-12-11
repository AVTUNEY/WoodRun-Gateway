using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Engine;

internal readonly record struct TypeCheck(ErrorValue? Error, bool SkipValidators)
{
    public static TypeCheck Passed { get; } = new(null, false);

    public static TypeCheck Accepted { get; } = new(null, true);

    public static TypeCheck Failed(ErrorValue error) => new(error, false);

    public static TypeCheck Failed(string message) => new(new ErrorMessage(message), false);

    public static TypeCheck From(ErrorValue? error) => error is null ? Passed : Failed(error);
}
