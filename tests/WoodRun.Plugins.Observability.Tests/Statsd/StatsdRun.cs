namespace WoodRun.Plugins.Observability.Tests.Statsd;

internal sealed record StatsdRun(IReadOnlyList<string> Metrics, string Hostname);
