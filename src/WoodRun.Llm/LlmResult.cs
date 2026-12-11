namespace WoodRun.Llm;

public readonly record struct LlmResult<T>(T? Value, string? Error)
{
    public bool IsSuccess => Error is null;
}
