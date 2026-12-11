namespace WoodRun.Data.Postgres.Events;

public sealed record ClusterEvent(string Id, string NodeId, string Channel, string Data, double At, double? NotBefore);
