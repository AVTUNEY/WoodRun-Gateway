using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoServiceMethod(string name, string inputType, string outputType, JsonObject options)
{
    public string Name { get; } = name;

    public string InputType { get; set; } = inputType;

    public string OutputType { get; set; } = outputType;

    public JsonObject Options { get; } = options;
}
