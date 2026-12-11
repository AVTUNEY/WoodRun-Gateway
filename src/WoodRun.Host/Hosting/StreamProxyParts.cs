using System.Security.Cryptography.X509Certificates;
using WoodRun.Proxy;
using WoodRun.Proxy.Snapshots;

namespace WoodRun.Host.Hosting;

internal sealed record StreamProxyParts(ProxySnapshotProvider Snapshots, ProxyOptions Options, Func<string?, X509Certificate2> Certificates);
