using System.Globalization;
using WoodRun.Configuration.Network;
using WoodRun.Configuration.Validation;

namespace WoodRun.Configuration.Building;

internal static class DerivedValues
{
    private const string Https = "https";
    private const int DefaultHttpsPort = 443;

    public static string? AttachAdminGuiOrigins(ConfigurationTable values)
    {
        var urls = values.GetList("admin_gui_url");
        if (urls.IsEmpty)
        {
            return null;
        }

        var origins = new List<string>();
        foreach (var url in urls)
        {
            if (UrlParser.Parse(url) is not { Scheme: { } scheme, Authority: { } authority })
            {
                return "admin_gui_url is invalid: " + url;
            }

            origins.Add(scheme + "://" + authority);
        }

        values.SetList("admin_gui_origin", origins);
        return null;
    }

    public static void AttachClusterTunnel(ConfigurationTable values)
    {
        if (!values.GetBoolean("cluster_use_proxy") || values.GetString(ProxyServerCheck.Property) is not { } proxyServer)
        {
            return;
        }

        if (UrlParser.Parse(proxyServer) is { Scheme: Https } parsed)
        {
            var port = parsed.Port ?? DefaultHttpsPort.ToString(CultureInfo.InvariantCulture);
            values.SetString("cluster_ssl_tunnel", parsed.Host + ":" + port);
        }
    }

    public static string? DisableRpcSyncWithoutRpc(ConfigurationTable values)
    {
        if (!values.GetBoolean("cluster_rpc_sync") || values.GetBoolean("cluster_rpc"))
        {
            return null;
        }

        values["cluster_rpc_sync"] = new BooleanValue(false);
        return "Cluster rpc sync has been forcibly disabled, please enable cluster RPC.";
    }
}
