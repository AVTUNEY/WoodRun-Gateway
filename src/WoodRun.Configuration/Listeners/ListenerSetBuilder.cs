using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration.Listeners;

internal static class ListenerSetBuilder
{
    public static ListenerSettings? Build(ConfigurationTable values, out string? error)
    {
        error = null;
        var proxy = Parse(values, "proxy_listen", ListenerFlags.Http, ref error);
        var stream = Parse(values, "stream_listen", ListenerFlags.Stream, ref error);
        var admin = Parse(values, "admin_listen", ListenerFlags.Http, ref error);
        var adminGui = Parse(values, "admin_gui_listen", ListenerFlags.Http, ref error);
        var status = Parse(values, "status_listen", ListenerFlags.Http, ref error);
        var cluster = Parse(values, "cluster_listen", ListenerFlags.Http, ref error);
        if (error is not null)
        {
            return null;
        }

        return new ListenerSettings
        {
            Proxy = proxy,
            Stream = stream,
            Admin = admin,
            AdminGui = adminGui,
            Status = status,
            Cluster = cluster,
        };
    }

    private static ImmutableArray<Listener> Parse(ConfigurationTable values, string property, ImmutableArray<ListenerFlag> flags, ref string? error)
    {
        if (error is not null)
        {
            return [];
        }

        var listeners = ListenerParser.Parse(values.GetList(property), flags);
        if (listeners is null)
        {
            error = property + " " + ListenerParser.Usage(flags);
            return [];
        }

        return listeners.Value;
    }
}
