using System.Net.Security;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal sealed class TlsHandshakeEvidence
{
    private readonly ConditionalWeakTable<SslStream, X509Certificate2Collection> _intermediates = [];

    public bool Record(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        if (sender is SslStream sslStream && chain is not null)
        {
            _intermediates.AddOrUpdate(sslStream, [.. chain.ChainPolicy.ExtraStore]);
        }

        return certificate is not null;
    }

    public X509Certificate2Collection IntermediatesFor(SslStream sslStream) =>
        _intermediates.TryGetValue(sslStream, out var intermediates) ? intermediates : [];
}
