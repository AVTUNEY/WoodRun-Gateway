namespace WoodRun.Configuration.Validation;

internal sealed class ClientCertificateCheck : IConfigurationCheck
{
    private const string Enabled = "client_ssl";
    private const string CertificateProperty = "client_ssl_cert";
    private const string KeyProperty = "client_ssl_cert_key";

    public void Check(ValidationContext context)
    {
        if (!context.Values.GetBoolean(Enabled))
        {
            return;
        }

        var certificate = context.Values.GetString(CertificateProperty);
        var key = context.Values.GetString(KeyProperty);
        if (certificate is not null && key is null)
        {
            context.AddError(KeyProperty + " must be specified");
        }
        else if (key is not null && certificate is null)
        {
            context.AddError(CertificateProperty + " must be specified");
        }

        if (certificate is not null)
        {
            context.Values.SetString(CertificateProperty, InlineMaterial.Certificate(context, CertificateProperty, certificate));
        }

        if (key is not null)
        {
            context.Values.SetString(KeyProperty, InlineMaterial.Key(context, KeyProperty, key));
        }
    }
}
