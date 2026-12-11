using WoodRun.Core.Entities;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Logging;

namespace WoodRun.Plugins.Observability.Zipkin;

internal readonly record struct ZipkinLogInput(
    ZipkinRequestState State,
    PhaseTimes Phases,
    IReadOnlyList<UpstreamTry>? Tries,
    Route? Route,
    Service? Service,
    Consumer? Consumer,
    Credential? Credential,
    int? Status)
{
    public bool IsHttp => Status is not null;
}
