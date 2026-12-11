using WoodRun.Configuration.Listeners;

namespace WoodRun.Configuration.Validation;

internal sealed class RoleCheck : IConfigurationCheck
{
    public const string ControlPlane = "control_plane";
    public const string DataPlane = "data_plane";

    private const string CertificateProperty = "cluster_cert";
    private const string KeyProperty = "cluster_cert_key";
    private const string CaProperty = "cluster_ca_cert";
    private const string LabelsProperty = "cluster_dp_labels";
    private const string Off = "off";

    public void Check(ValidationContext context)
    {
        var role = context.Values.GetString("role");
        if (role is ControlPlane or DataPlane)
        {
            LoadClusterCertificates(context);
        }

        if (role == ControlPlane)
        {
            CheckControlPlane(context);
        }
        else if (role == DataPlane)
        {
            CheckDataPlane(context);
        }
        else if (!context.Values.GetList(LabelsProperty).IsEmpty)
        {
            context.AddError("cluster_dp_labels can only be used when role = \"data_plane\"");
        }
    }

    private static void LoadClusterCertificates(ValidationContext context)
    {
        var values = context.Values;
        if (values.GetString(CertificateProperty) is not { } certificate || values.GetString(KeyProperty) is not { } key)
        {
            context.AddError("cluster certificate and key must be provided to use Hybrid mode");
        }
        else
        {
            values.SetString(CertificateProperty, InlineMaterial.Certificate(context, CertificateProperty, certificate));
            values.SetString(KeyProperty, InlineMaterial.Key(context, KeyProperty, key));
        }

        if (values.GetString(CaProperty) is { } ca)
        {
            values.SetString(CaProperty, InlineMaterial.Certificate(context, CaProperty, ca));
        }
    }

    private static void CheckControlPlane(ValidationContext context)
    {
        var values = context.Values;
        if (ListenerParser.IsOff(values.GetList("admin_listen")))
        {
            context.AddError("admin_listen must be specified when role = \"control_plane\"");
        }

        if (values.GetString("cluster_mtls") == "pki" && values.GetString(CaProperty) is null)
        {
            context.AddError("cluster_ca_cert must be specified when cluster_mtls = \"pki\"");
        }

        if (ListenerParser.IsOff(values.GetList("cluster_listen")))
        {
            context.AddError("cluster_listen must be specified when role = \"control_plane\"");
        }

        if (values.GetString("database") == Off)
        {
            context.AddError("in-memory storage can not be used when role = \"control_plane\"");
        }

        if (values.GetBoolean("cluster_use_proxy"))
        {
            context.AddError("cluster_use_proxy can not be used when role = \"control_plane\"");
        }

        if (!values.GetList(LabelsProperty).IsEmpty)
        {
            context.AddError("cluster_dp_labels can not be used when role = \"control_plane\"");
        }
    }

    private static void CheckDataPlane(ValidationContext context)
    {
        var values = context.Values;
        if (ListenerParser.IsOff(values.GetList("proxy_listen")))
        {
            context.AddError("proxy_listen must be specified when role = \"data_plane\"");
        }

        if (values.GetString("database") != Off)
        {
            context.AddError("only in-memory storage can be used when role = \"data_plane\"\nHint: set database = off in your woodrun.conf");
        }

        TrustClusterCertificate(values);
        if (values.GetBoolean("cluster_use_proxy") && values.GetString(ProxyServerCheck.Property) is null)
        {
            context.AddError("cluster_use_proxy is turned on but no proxy_server is configured");
        }

        if (ClusterLabels.Validate(values.GetList(LabelsProperty)) is { } labelError)
        {
            context.AddError(labelError);
        }
    }

    private static void TrustClusterCertificate(Building.ConfigurationTable values)
    {
        var trusted = values.GetList(TrustedCertificateCheck.Property).ToList();
        var mode = values.GetString("cluster_mtls");
        var extra = mode == "shared" ? values.GetString(CertificateProperty) : mode is "pki" or "pki_check_cn" ? values.GetString(CaProperty) : null;
        if (extra is not null)
        {
            trusted.Add(extra);
        }

        values.SetList(TrustedCertificateCheck.Property, trusted);
    }
}
