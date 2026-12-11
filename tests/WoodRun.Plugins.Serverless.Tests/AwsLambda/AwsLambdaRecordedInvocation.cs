namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal sealed record AwsLambdaRecordedInvocation(string Method, string Path, string Query, IReadOnlyDictionary<string, string> Headers, string Body);
