namespace WoodRun.Llm.Filters;

public readonly record struct AiFilterResult(string? Error)
{
    public static AiFilterResult Ok { get; } = new(null);

    public bool IsSuccess => Error is null;

    public static AiFilterResult Fail(string error) => new(error);
}
