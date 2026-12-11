using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed record AwsLambdaProxyResponse(int Status, JsonObject Headers, byte[] Body);
