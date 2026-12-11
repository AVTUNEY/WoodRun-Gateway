using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema;

public sealed record ProcessResult(JsonObject? Data, ErrorTree? Errors, bool CheckImmutableFields = false)
{
    public bool IsValid => Errors is null;

    public static ProcessResult Ok(JsonObject data, bool checkImmutableFields = false) => new(data, null, checkImmutableFields);

    public static ProcessResult Fail(ErrorTree errors) => new(null, errors);
}
