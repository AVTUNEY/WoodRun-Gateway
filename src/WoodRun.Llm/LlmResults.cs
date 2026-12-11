namespace WoodRun.Llm;

public static class LlmResults
{
    public static LlmResult<T> Ok<T>(T value) => new(value, null);

    public static LlmResult<T> Fail<T>(string error) => new(default, error);
}
