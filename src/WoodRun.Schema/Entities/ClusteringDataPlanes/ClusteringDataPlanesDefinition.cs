using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.ClusteringDataPlanes;

internal static class ClusteringDataPlanesDefinition
{
    public const string Name = "clustering_data_planes";

    private const int ConfigHashLength = 32;

    public static IReadOnlyList<string> SyncStatuses { get; } =
    [
        "unknown",
        "normal",
        "woodrun_version_incompatible",
        "plugin_set_incompatible",
        "plugin_version_incompatible",
        "filter_set_incompatible",
    ];

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        DbExport = false,
        GenerateAdminApi = false,
        AdminApiName = "clustering/data-planes",
        Ttl = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id", Required = true },
            CommonTypedefs.AutoTimestampSeconds with { Name = "last_seen" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            NetworkTypedefs.Ip with { Name = "ip", Required = true },
            new FieldDefinition { Name = "config_hash", Type = FieldType.String, LenEq = ConfigHashLength },
            NetworkTypedefs.Host with { Name = "hostname", Required = true },
            CommonTypedefs.SemanticVersion with { Name = "version" },
            new FieldDefinition
            {
                Name = "sync_status",
                Type = FieldType.String,
                Required = true,
                OneOf = CommonTypedefs.Literals(SyncStatuses),
                Default = "unknown",
                Description = "The status of the clustering data planes sync.",
            },
            new FieldDefinition
            {
                Name = "labels",
                Type = FieldType.Map,
                Keys = new FieldDefinition { Type = FieldType.String },
                Values = new FieldDefinition { Type = FieldType.String },
                Description = "Custom key value pairs as meta-data for DPs.",
            },
            new FieldDefinition
            {
                Name = "cert_details",
                Type = FieldType.Record,
                Fields = [new FieldDefinition { Name = "expiry_timestamp", Type = FieldType.Number, Timestamp = true, Required = false }],
                Description = "Certificate details of the DPs.",
            },
            new FieldDefinition
            {
                Name = "rpc_capabilities",
                Type = FieldType.Set,
                Elements = CommonTypedefs.Capability,
                Description = "An array of RPC capabilities this node supports.",
            },
        ],
    };
}
