namespace WoodRun.Llm.Tests.Support;

internal sealed record AzureTokenRequest(string Method, string Path, string Query, string Metadata, string Body);
