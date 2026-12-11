using System.Text.Json.Serialization;
using WoodRun.Plugins.Serverless.AwsLambda;
using WoodRun.Plugins.Serverless.AzureFunctions;

namespace WoodRun.Plugins.Serverless;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(AwsLambdaConfig))]
[JsonSerializable(typeof(AzureFunctionsConfig))]
internal sealed partial class ServerlessJsonContext : JsonSerializerContext;
