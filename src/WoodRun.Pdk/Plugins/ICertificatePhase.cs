using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Pdk.Plugins;

public interface ICertificatePhase
{
    X509Certificate2? SelectCertificate(string serverName);
}
