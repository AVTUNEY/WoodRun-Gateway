namespace WoodRun.Core.Counters;

public sealed record ClusterCounterKey(string Identifier, string Period, long PeriodStartSeconds, string ServiceId, string RouteId, long ExpirationSeconds);
