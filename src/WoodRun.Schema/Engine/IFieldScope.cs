using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Engine;

internal interface IFieldScope
{
    FieldDefinition? FindField(string path);

    ErrorValue? ValidateField(FieldDefinition field, JsonNode? value);
}
