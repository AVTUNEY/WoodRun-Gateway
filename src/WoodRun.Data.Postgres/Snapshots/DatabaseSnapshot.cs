using WoodRun.Core.Snapshots;

namespace WoodRun.Data.Postgres.Snapshots;

public sealed record DatabaseSnapshot(ConfigSnapshot Snapshot, TimeSpan? NextExpiry);
