using WoodRun.Configuration.Properties;

namespace WoodRun.Configuration.Validation;

internal sealed class TrustedCertificateCheck : IConfigurationCheck
{
    public const string Property = "lua_ssl_trusted_certificate";

    private const string SystemBundle = "system";

    public void Check(ValidationContext context)
    {
        if (context.Values[Property] is null)
        {
            return;
        }

        var resolved = new List<string>();
        foreach (var entry in context.Values.GetList(Property))
        {
            var certificate = entry == SystemBundle ? FindSystemBundle(context) ?? SystemBundle : entry;
            if (certificate != SystemBundle)
            {
                resolved.Add(InlineMaterial.Certificate(context, Property, certificate));
            }
        }

        context.Values.SetList(Property, resolved);
    }

    private static string? FindSystemBundle(ValidationContext context) =>
        KnownNames.SystemTrustedCertificatePaths.FirstOrDefault(context.FileSystem.Exists);
}
