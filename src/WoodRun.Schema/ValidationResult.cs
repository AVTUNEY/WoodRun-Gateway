using WoodRun.Schema.Errors;

namespace WoodRun.Schema;

public sealed record ValidationResult(ErrorTree? Errors)
{
    public static ValidationResult Valid { get; } = new((ErrorTree?)null);

    public bool IsValid => Errors is null;

    public static ValidationResult From(ErrorTree errors) => errors.IsEmpty ? Valid : new(errors);
}
