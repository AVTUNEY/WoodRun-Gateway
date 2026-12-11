using WoodRun.Core.Tools;

namespace WoodRun.Router.Snapshot;

public sealed record UpstreamUrl(HostnameType Type, string? Host, int? Port, string? Path);
