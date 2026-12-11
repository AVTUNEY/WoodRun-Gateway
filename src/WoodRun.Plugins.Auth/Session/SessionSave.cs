using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Auth.Session;

internal sealed record SessionSave(StringValues Cookies, SessionMeta Meta, SessionStorageWrite? StorageWrite, bool Remember);
