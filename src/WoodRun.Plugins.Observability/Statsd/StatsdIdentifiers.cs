namespace WoodRun.Plugins.Observability.Statsd;

internal static class StatsdIdentifiers
{
    public const string ServiceId = "service_id";
    public const string ServiceName = "service_name";
    public const string ServiceHost = "service_host";
    public const string ServiceNameOrHost = "service_name_or_host";
    public const string WorkspaceId = "workspace_id";
    public const string WorkspaceName = "workspace_name";

    private const string DefaultWorkspaceName = "default";

    public static IReadOnlyList<string> Services { get; } = [ServiceId, ServiceName, ServiceHost, ServiceNameOrHost];

    public static IReadOnlyList<string> Workspaces { get; } = [WorkspaceId, WorkspaceName];

    public static string? Service(string identifier, MetricsService? service) => identifier switch
    {
        ServiceId => service?.Id,
        ServiceName => service?.Name,
        ServiceHost => service?.Host,
        _ => service is null ? null : service.Name ?? service.Host,
    };

    public static string Workspace(string identifier, string workspaceId) =>
        identifier == WorkspaceName ? DefaultWorkspaceName : workspaceId;
}
