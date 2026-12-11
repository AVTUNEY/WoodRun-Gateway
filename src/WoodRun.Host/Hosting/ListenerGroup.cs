using System.Security.Cryptography.X509Certificates;
using WoodRun.Configuration;

namespace WoodRun.Host.Hosting;

internal sealed record ListenerGroup(IReadOnlyList<Listener> Listeners, Func<string?, X509Certificate2> Certificates, long? MaxRequestBodySize = null);
