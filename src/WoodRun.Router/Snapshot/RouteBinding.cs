using WoodRun.Core.Entities;

namespace WoodRun.Router.Snapshot;

public sealed record RouteBinding(Route Route, Service? Service);
