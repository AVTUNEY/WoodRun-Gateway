using WoodRun.Configuration;
using WoodRun.Data.Postgres.Events;
using WoodRun.Data.Postgres.Sync;

namespace WoodRun.Host.Hosting;

internal static class DatabaseSyncOptionsFactory
{
    private const double DefaultCleanupSeconds = 300;

    public static ClusterEventOptions Events(WoodRunConfiguration configuration) => new()
    {
        PollInterval = configuration.Database.UpdateFrequency ?? ClusterEventOptions.DefaultPollInterval,
        PollOffset = configuration.Database.UpdatePropagation ?? 0,
        PollDelay = configuration.Database.UpdatePropagation ?? 0,
    };

    public static DatabaseSyncOptions Sync(WoodRunConfiguration configuration) => new()
    {
        PollInterval = TimeSpan.FromSeconds(configuration.Database.UpdateFrequency ?? ClusterEventOptions.DefaultPollInterval),
        CleanupInterval = configuration.Listeners.Admin.Length > 0
            ? TimeSpan.FromSeconds(configuration.Database.TtlCleanupInterval ?? DefaultCleanupSeconds)
            : null,
    };
}
