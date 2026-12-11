using System.Buffers.Text;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionProperties
{
    private static readonly Dictionary<string, SessionProperty> _byName = new(StringComparer.Ordinal)
    {
        ["id"] = SessionProperty.Id,
        ["audience"] = SessionProperty.Audience,
        ["subject"] = SessionProperty.Subject,
        ["timeout"] = SessionProperty.Timeout,
        ["idling-timeout"] = SessionProperty.IdlingTimeout,
        ["rolling-timeout"] = SessionProperty.RollingTimeout,
        ["absolute-timeout"] = SessionProperty.AbsoluteTimeout,
    };

    public static IReadOnlyList<SessionProperty> Resolve(IReadOnlyList<string>? names) =>
        names is null ? [] : [.. names.Where(_byName.ContainsKey).Select(name => _byName[name])];

    public static string HeaderName(SessionProperty property) => property switch
    {
        SessionProperty.Id => "Session-Id",
        SessionProperty.Audience => "Session-Audience",
        SessionProperty.Subject => "Session-Subject",
        SessionProperty.Timeout => "Session-Timeout",
        SessionProperty.IdlingTimeout => "Session-Idling-Timeout",
        SessionProperty.RollingTimeout => "Session-Rolling-Timeout",
        _ => "Session-Absolute-Timeout",
    };

    public static string? Value(SessionState session, SessionProperty property) => property switch
    {
        SessionProperty.Id => session.Meta is { } meta ? Base64Url.EncodeToString(meta.Sid) : null,
        SessionProperty.Audience => session.Data.Audience,
        SessionProperty.Subject => session.Data.Subject,
        _ => Number(Timeout(session, property)),
    };

    private static double? Timeout(SessionState session, SessionProperty property)
    {
        if (session.Meta is not { } meta)
        {
            return null;
        }

        var settings = session.Settings;
        var absoluteElapsed = meta.Timestamp - meta.CreationTime;
        var rollingElapsed = absoluteElapsed - meta.RollingOffset;
        var idlingElapsed = rollingElapsed - meta.IdlingOffset;
        return property switch
        {
            SessionProperty.IdlingTimeout => Remaining(settings.IdlingTimeout, idlingElapsed, enabled: settings.IdlingTimeout != 0),
            SessionProperty.RollingTimeout => Remaining(settings.RollingTimeout, rollingElapsed, enabled: settings.RollingTimeout != 0),
            SessionProperty.AbsoluteTimeout => Remaining(settings.AbsoluteTimeout, absoluteElapsed, enabled: settings.AbsoluteTimeout != 0),
            _ => Minimum(
                Minimum(Remaining(settings.IdlingTimeout, idlingElapsed, enabled: settings.IdlingTimeout > 0), Remaining(settings.RollingTimeout, rollingElapsed, enabled: settings.RollingTimeout > 0)),
                Remaining(settings.AbsoluteTimeout, absoluteElapsed, enabled: settings.AbsoluteTimeout > 0)),
        };
    }

    private static double? Remaining(double timeout, long elapsed, bool enabled) => enabled ? timeout - elapsed : null;

    private static double? Minimum(double? first, double? second) =>
        first is { } left && second is { } right ? Math.Min(left, right) : first ?? second;

    private static string? Number(double? value) => value is { } number ? LuaNumberText.Format(number) : null;
}
