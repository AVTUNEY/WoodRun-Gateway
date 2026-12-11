namespace WoodRun.Router.Atc.Parsing.Literals;

internal readonly record struct LiteralResult<T>(T? Value, string? Error)
{
    public static LiteralResult<T> Ok(T value) => new(value, null);

    public static LiteralResult<T> Fail(string error) => new(default, error);
}
