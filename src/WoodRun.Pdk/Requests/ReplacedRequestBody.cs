using Microsoft.AspNetCore.Http.Features;

namespace WoodRun.Pdk.Requests;

internal sealed class ReplacedRequestBody : IHttpRequestBodyDetectionFeature
{
    public static ReplacedRequestBody Instance { get; } = new();

    public bool CanHaveBody => true;
}
