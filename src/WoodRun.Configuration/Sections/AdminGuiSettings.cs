using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record AdminGuiSettings
{
    public required ImmutableArray<string> Urls { get; init; }

    public ImmutableArray<string>? Origins { get; init; }

    public string? Path { get; init; }

    public string? ApiUrl { get; init; }

    public bool CspHeader { get; init; }

    public string? AccessLog { get; init; }

    public string? ErrorLog { get; init; }

    internal static AdminGuiSettings From(ConfigurationTable values) => new()
    {
        Urls = values.GetList("admin_gui_url"),
        Origins = values["admin_gui_origin"] is ListValue origins ? origins.Items : null,
        Path = values.GetString("admin_gui_path"),
        ApiUrl = values.GetString("admin_gui_api_url"),
        CspHeader = values.GetBoolean("admin_gui_csp_header"),
        AccessLog = values.GetString("admin_gui_access_log"),
        ErrorLog = values.GetString("admin_gui_error_log"),
    };
}
