namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed record AwsLambdaInvocation(int Status, ServerlessResponseHeaders Headers, AwsLambdaContent Content);
