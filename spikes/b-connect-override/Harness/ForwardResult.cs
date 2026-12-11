using WoodRun.Spikes.ConnectOverride.Upstream;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Spikes.ConnectOverride.Harness;

internal sealed record ForwardResult(int StatusCode, ForwarderError Error, Exception? Exception, TimeSpan Elapsed, IHeaderDictionary Headers)
{
    public const string ReadTimeout = "Read";
    private const string Missing = "-";

    public double ElapsedMs => Elapsed.TotalMilliseconds;

    public string Header(string name) => Headers.TryGetValue(name, out var value) ? value.ToString() : Missing;

    public string Failure => FindInChain<UpstreamTimeoutException>() is { } timeout
        ? timeout.Kind.ToString()
        : IsActivityTimeout() ? ReadTimeout : Error.ToString();

    public T? FindInChain<T>()
        where T : Exception
    {
        for (var current = Exception; current is not null; current = current.InnerException)
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }

    private bool IsActivityTimeout() => Error is ForwarderError.RequestTimedOut || FindInChain<OperationCanceledException>() is not null;
}
