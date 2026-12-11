using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Auth.Session;

internal sealed record SessionDestroy(StringValues Cookies, string? StorageKey);
