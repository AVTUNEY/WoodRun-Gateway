using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Loading;

public sealed record DeclarativeParseResult
{
    public DeclarativeConfiguration? Configuration { get; init; }

    public ErrorTree? Errors { get; init; }

    public string? ErrorText { get; init; }

    public JsonObject? Input { get; init; }

    public bool IsValid => Configuration is not null;

    public static DeclarativeParseResult Ok(DeclarativeConfiguration configuration, JsonObject input) =>
        new() { Configuration = configuration, Input = input };

    public static DeclarativeParseResult Fail(ErrorTree errors, string errorText, JsonObject? input) =>
        new() { Errors = errors, ErrorText = errorText, Input = input };
}
