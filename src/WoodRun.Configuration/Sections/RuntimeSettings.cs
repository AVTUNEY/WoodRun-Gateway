using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record RuntimeSettings
{
    public required string RouterFlavor { get; init; }

    public required string WorkerConsistency { get; init; }

    public double? WorkerStateUpdateFrequency { get; init; }

    public string? NodeId { get; init; }

    public bool AnonymousReports { get; init; }

    public bool Kic { get; init; }

    public bool RequestDebug { get; init; }

    public string? RequestDebugToken { get; init; }

    public required ImmutableArray<string> TracingInstrumentations { get; init; }

    public double? TracingSamplingRate { get; init; }

    public double? MaxRequestHeaders { get; init; }

    public double? MaxResponseHeaders { get; init; }

    public double? MaxUriArguments { get; init; }

    public double? MaxPostArguments { get; init; }

    internal static RuntimeSettings From(ConfigurationTable values) => new()
    {
        RouterFlavor = values.GetString("router_flavor") ?? string.Empty,
        WorkerConsistency = values.GetString("worker_consistency") ?? string.Empty,
        WorkerStateUpdateFrequency = values.GetNumber("worker_state_update_frequency"),
        NodeId = values.GetString("node_id"),
        AnonymousReports = values.GetBoolean("anonymous_reports"),
        Kic = values.GetBoolean("kic"),
        RequestDebug = values.GetBoolean("request_debug"),
        RequestDebugToken = values.GetString("request_debug_token"),
        TracingInstrumentations = values.GetList("tracing_instrumentations"),
        TracingSamplingRate = values.GetNumber("tracing_sampling_rate"),
        MaxRequestHeaders = values.GetNumber("lua_max_req_headers"),
        MaxResponseHeaders = values.GetNumber("lua_max_resp_headers"),
        MaxUriArguments = values.GetNumber("lua_max_uri_args"),
        MaxPostArguments = values.GetNumber("lua_max_post_args"),
    };
}
