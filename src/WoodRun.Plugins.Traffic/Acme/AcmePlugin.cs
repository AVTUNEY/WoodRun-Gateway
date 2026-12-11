using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Http.Features;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmePlugin(AcmeConfig config, AcmeRuntime runtime, AcmeDomains domains) : IPluginHandler, IAccessPhase, ICertificatePhase
{
    private const string ChallengePrefix = "/.well-known/acme-challenge/";
    private const string SanityToken = "x";
    private const string SanityBody = "Not found\n";
    private const string HttpScheme = "http";

    public AcmeConfig Config => config;

    public ValueTask AccessAsync(PluginContext context)
    {
        var request = context.Request;
        if (!string.Equals(request.Scheme, HttpScheme, StringComparison.Ordinal))
        {
            return ValueTask.CompletedTask;
        }

        var host = request.Host;
        if (host.Length == 0 || !domains.Allows(config, host.ToLowerInvariant()))
        {
            return ValueTask.CompletedTask;
        }

        var path = request.Path;
        if (path.Length <= ChallengePrefix.Length || !path.StartsWith(ChallengePrefix, StringComparison.Ordinal))
        {
            return ValueTask.CompletedTask;
        }

        if (path.AsSpan(ChallengePrefix.Length).SequenceEqual(SanityToken))
        {
            context.Response.Exit(404, SanityBody);
            return ValueTask.CompletedTask;
        }

        return new ValueTask(ServeChallengeAsync(context));
    }

    public X509Certificate2? SelectCertificate(string serverName)
    {
        var host = serverName.ToLowerInvariant();
        if (!domains.Allows(config, host))
        {
            return null;
        }

        var pending = AcmeCertKeys.LoadCachedAsync(runtime.Context(), config, host, CancellationToken.None);
        if (!pending.IsCompletedSuccessfully)
        {
            _ = FollowUpAsync(pending, host);
            return runtime.Cache.Stale<X509Certificate2>(AcmeReservedWords.CertKeyKeyPrefix + host);
        }

        return Serve(pending.Result, host);
    }

    private X509Certificate2? Serve(AcmeCached<X509Certificate2> loaded, string host)
    {
        if (loaded.Error is { } error)
        {
            AcmeLog.CertKeyUnavailable(runtime.Logger, error);
            return null;
        }

        if (loaded.Value is null)
        {
            StartIssuance(host);
        }

        return loaded.Value;
    }

    private async Task FollowUpAsync(Task<AcmeCached<X509Certificate2>> pending, string host) => Serve(await pending, host);

    private void StartIssuance(string host)
    {
        if (runtime.IsDataPlane && config.Storage == AcmeSchema.WoodRunStorage)
        {
            AcmeLog.HybridWoodRunStorage(runtime.Logger);
            return;
        }

        _ = IssueAsync(host);
    }

    private async Task IssueAsync(string host)
    {
        await Task.Yield();
        try
        {
            var context = runtime.Context();
            var (ok, error) = await AcmeIssuer.UpdateCertificateAsync(context, config, host, null, CancellationToken.None);
            if (error is not null)
            {
                AcmeLog.UpdateFailed(runtime.Logger, host, error);
                return;
            }

            if (ok && await AcmeRenewal.StoreRenewConfigAsync(context, config, host, CancellationToken.None) is { } renewError)
            {
                AcmeLog.StoreRenewFailed(runtime.Logger, host, renewError);
            }
        }
        catch (Exception exception) when (exception is IOException or HttpRequestException or System.Security.Cryptography.CryptographicException or InvalidOperationException)
        {
            AcmeLog.BackgroundFailed(runtime.Logger, exception.Message);
        }
    }

    private async Task ServeChallengeAsync(PluginContext context)
    {
        var acme = runtime.Context(context.Snapshot);
        var cancellationToken = context.Http.RequestAborted;
        if (await AcmeAccounts.CreateAsync(acme, config, cancellationToken) is { } accountError)
        {
            AcmeLog.AccountFailed(runtime.Logger, accountError);
            return;
        }

        var (client, clientError) = await AcmeAccounts.NewClientAsync(acme, config, cancellationToken);
        if (client is null)
        {
            AcmeLog.ClientFailed(runtime.Logger, clientError ?? "");
            return;
        }

        var requestUri = context.Http.Features.Get<IHttpRequestFeature>()?.RawTarget ?? context.Request.RawPath;
        var answer = await client.Challenge.ServeAsync(requestUri, cancellationToken);
        if (answer.Body is { } body)
        {
            context.Response.Exit(answer.Status, body);
            return;
        }

        context.Response.Error(answer.Status);
    }
}
