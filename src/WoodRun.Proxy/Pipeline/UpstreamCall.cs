using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WoodRun.Balancer;
using WoodRun.Core.Entities;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Proxy.Pipeline;

internal sealed class UpstreamCall(ProxyExchange exchange, Service service, UpstreamBalancer? balancer, UpstreamDependencies dependencies)
{
    private const int DefaultRetries = 5;
    private const string NoPeer = "failure to get a peer from the ring-balancer";
    private const string NameResolutionFailed = "name resolution failed";

    private readonly PeerHandle _handle = balancer is null ? PeerHandle.None : new();
    private string _hashValue = "";

    public async Task RunAsync()
    {
        var context = exchange.Context;
        if (balancer is not null)
        {
            await balancer.EnsureResolvedAsync(dependencies.Resolver, context.RequestAborted);
            _hashValue = HashValues.Compute(exchange, balancer.Upstream);
        }

        var retries = service.Retries ?? DefaultRetries;
        var lastStatus = StatusCodes.Status502BadGateway;
        for (var attempt = 0; attempt <= retries; attempt++)
        {
            var selectedAt = Stopwatch.GetTimestamp();
            var target = await SelectAsync(context.RequestAborted);
            exchange.Tries?.Start(target, selectedAt);
            if (target.Endpoint is null)
            {
                await FailAsync(attempt, target.ErrorStatus, target.Error!);
                return;
            }

            var outcome = await ForwardAsync(target);
            if (outcome is null)
            {
                return;
            }

            lastStatus = outcome.Value.Status;
            exchange.Tries?.Fail(lastStatus, outcome.Value.Retryable && attempt < retries);
            if (!outcome.Value.Retryable || attempt == retries)
            {
                break;
            }

            ReportFailedTry(lastStatus);
        }

        await FinishFailureAsync(lastStatus);
    }

    private Task FinishFailureAsync(int status)
    {
        ReportFinal(status);
        balancer?.Release(_handle);
        return GatewayResponses.UpstreamFailureAsync(exchange, status);
    }

    private async ValueTask<UpstreamTarget> SelectAsync(CancellationToken cancellationToken)
    {
        if (exchange.Plugins?.Context.Overrides is { TargetHost: { } targetHost } overrides)
        {
            return await ResolveAsync(targetHost, overrides.TargetPort, cancellationToken);
        }

        if (balancer is null)
        {
            return await ResolveAsync(service.Host, service.Port, cancellationToken);
        }

        var result = balancer.GetPeer(_handle, _hashValue);
        if (result.Peer is not { } peer)
        {
            return UpstreamTarget.Failed(StatusCodes.Status503ServiceUnavailable, NoPeer);
        }

        var hostname = balancer.Upstream.HostHeader ?? peer.HostHeader ?? peer.Address.IpText;
        return UpstreamTarget.Found(new IPEndPoint(peer.Ip, peer.Port), hostname);
    }

    private async ValueTask<UpstreamTarget> ResolveAsync(string host, int port, CancellationToken cancellationToken)
    {
        var (address, resolvedPort, error) = await dependencies.Resolver.ResolveAsync(host, port, cancellationToken, exchange.Timing, exchange.Plugins?.Context.Spans);
        return address is not null
            ? UpstreamTarget.Found(new IPEndPoint(address, resolvedPort), host)
            : NameResolutionFailure(error);
    }

    private void ReportFailedTry(int status)
    {
        if (status == StatusCodes.Status504GatewayTimeout)
        {
            balancer?.ReportTimeout(_handle);
            return;
        }

        balancer?.ReportTcpFailure(_handle);
    }

    private void ReportFinal(int status)
    {
        if (status == StatusCodes.Status504GatewayTimeout)
        {
            balancer?.ReportTimeout(_handle);
            return;
        }

        balancer?.ReportHttpStatus(_handle, status);
    }

    private static UpstreamTarget NameResolutionFailure(string? error) =>
        error is null || error == WoodRun.Balancer.Dns.DnsErrors.Server(WoodRun.Balancer.Dns.DnsErrors.NameError) || error == WoodRun.Balancer.Dns.DnsErrors.Client(WoodRun.Balancer.Dns.DnsErrors.Empty)
            ? UpstreamTarget.Failed(StatusCodes.Status503ServiceUnavailable, NameResolutionFailed)
            : UpstreamTarget.Failed(StatusCodes.Status500InternalServerError, error);

    private Task FailAsync(int attempt, int status, string message) =>
        attempt == 0 ? GatewayResponses.ErrorAsync(exchange, status, message) : GatewayResponses.UpstreamFailureAsync(exchange, status);

    private async ValueTask<(int Status, bool Retryable)?> ForwardAsync(UpstreamTarget target)
    {
        var context = exchange.Context;
        var overrides = exchange.Plugins?.Context.Overrides;
        exchange.Timing?.BeginBalance(exchange.Plugins?.Context.IsBufferedProxying == true);
        var plan = UpstreamPlans.Build(exchange.Match!, service, target.Endpoint!, target.Hostname, dependencies.PoolNames, exchange.Snapshot.UpstreamTls.For(service), overrides?.Host, overrides?.Scheme);
        exchange.Timing?.Leave();
        if (exchange.Plugins is { } plugins)
        {
            plugins.Context.Proxied = true;
        }

        var started = Stopwatch.GetTimestamp();
        var error = await dependencies.Forward(exchange, plan);
        if (error == ForwarderError.None)
        {
            ReportFinal(context.Response.StatusCode);
            balancer?.AfterBalance(_handle, Stopwatch.GetElapsedTime(started));
            balancer?.Release(_handle);
            return null;
        }

        var exception = context.Features.Get<IForwarderErrorFeature>()?.Exception;
        ProxyLog.UpstreamFailed(dependencies.Logger, error, plan.HostHeader, exception);
        if (context.Response.HasStarted)
        {
            balancer?.Release(_handle);
            return null;
        }

        var status = ForwarderFailures.StatusFor(context, error);
        var retryable = ForwarderFailures.IsRetryable(context, error);
        context.Response.Clear();
        context.Features.Set<IForwarderErrorFeature>(null);
        return (status, retryable);
    }
}
