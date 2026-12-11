using System.Text.Json.Serialization;
using WoodRun.Plugins.Traffic.RequestTermination;

namespace WoodRun.Plugins.Traffic;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(RequestTerminationConfig))]
[JsonSerializable(typeof(Cors.CorsConfig))]
[JsonSerializable(typeof(IpRestriction.IpRestrictionConfig))]
[JsonSerializable(typeof(RequestSizeLimiting.RequestSizeLimitingConfig))]
[JsonSerializable(typeof(Redirect.RedirectConfig))]
[JsonSerializable(typeof(RateLimiting.RateLimitingConfig))]
[JsonSerializable(typeof(ProxyCache.ProxyCacheConfig))]
[JsonSerializable(typeof(BotDetection.BotDetectionConfig))]
[JsonSerializable(typeof(ResponseRatelimiting.ResponseRatelimitingConfig))]
[JsonSerializable(typeof(Acme.AcmeConfig))]
internal sealed partial class TrafficJsonContext : JsonSerializerContext;
