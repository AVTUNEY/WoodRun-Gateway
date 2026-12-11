namespace WoodRun.Plugins.Observability.Tests.Support;

internal readonly record struct ZipkinIntegrationPorts(int Http, int Grpc, int Stream);
