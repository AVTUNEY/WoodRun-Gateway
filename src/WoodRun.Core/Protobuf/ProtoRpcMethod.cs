using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

public sealed record ProtoRpcMethod(string? Package, string Service, string Name, string InputType, string OutputType, JsonObject Options);
