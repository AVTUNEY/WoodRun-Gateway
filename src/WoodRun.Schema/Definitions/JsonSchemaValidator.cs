using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public delegate CheckResult JsonSchemaValidator(JsonNode? value);
