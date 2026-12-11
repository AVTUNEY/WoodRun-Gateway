using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Engine;

internal sealed record ValueValidator(
    string Name,
    Func<FieldDefinition, bool> IsDeclared,
    Func<JsonNode, FieldDefinition, ValidatorOutcome> Check,
    string DefaultTemplate);
