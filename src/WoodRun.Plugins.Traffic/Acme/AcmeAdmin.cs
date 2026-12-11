using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;

namespace WoodRun.Plugins.Traffic.Acme;

public sealed class AcmeAdmin(AcmeDefinition definition)
{
    private AcmeRuntime Runtime => definition.Runtime;

    public async Task<AcmeAdminResult> CreateAsync(ConfigSnapshot snapshot, JsonObject parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (FindPlugin(snapshot) is not { } config)
        {
            return new AcmeAdminResult(StatusCodes.Status404NotFound);
        }

        if (AcmeJson.String(parameters["host"]) is not { } host)
        {
            return AcmeAdminResult.Message(StatusCodes.Status400BadRequest, "host must be provided and containing a single domain");
        }

        if (host.Contains(':', StringComparison.Ordinal))
        {
            return AcmeAdminResult.Message(StatusCodes.Status400BadRequest, "port is not allowed in host");
        }

        if (IsTrue(parameters["test_http_challenge_flow"]))
        {
            return await AcmeSanityCheck.RunAsync(Runtime, config, host);
        }

        var context = Runtime.Context(snapshot);
        var (_, error) = await AcmeIssuer.UpdateCertificateAsync(context, config, host, null, CancellationToken.None);
        if (error is not null)
        {
            return AcmeAdminResult.Message(StatusCodes.Status500InternalServerError, "failed to update certificate: " + error);
        }

        if (await AcmeRenewal.StoreRenewConfigAsync(context, config, host, CancellationToken.None) is { } renewError)
        {
            return AcmeAdminResult.Message(StatusCodes.Status500InternalServerError, "failed to store renew config: " + renewError);
        }

        return AcmeAdminResult.Message(StatusCodes.Status201Created, "certificate for host " + host + " is created");
    }

    public AcmeAdminResult Renew()
    {
        _ = definition.RenewAsync();
        return AcmeAdminResult.Message(StatusCodes.Status202Accepted, "Renewal process started successfully");
    }

    public async Task<AcmeAdminResult> ListAsync(ConfigSnapshot snapshot, JsonObject parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (FindPlugin(snapshot) is not { } config)
        {
            return new AcmeAdminResult(StatusCodes.Status404NotFound);
        }

        var context = Runtime.Context(snapshot);
        var (hosts, error) = await AcmeRenewal.LoadRenewHostsAsync(context, config, CancellationToken.None);
        if (hosts is null)
        {
            return AcmeAdminResult.Message(StatusCodes.Status500InternalServerError, error ?? "");
        }

        var invalidOnly = IsLuaTruthy(parameters["invalid_only"], parameters.ContainsKey("invalid_only"));
        var data = new JsonArray();
        foreach (var host in hosts)
        {
            var (certKey, loadError) = await AcmeCertKeys.LoadAsync(context, config, host, CancellationToken.None);
            if (loadError is not null)
            {
                return AcmeAdminResult.Message(StatusCodes.Status500InternalServerError, loadError);
            }

            if (certKey is null)
            {
                AcmeLog.RenewHostMissing(Runtime.Logger, host);
                continue;
            }

            var described = AcmeCertificateInfo.Describe(certKey.Cert, Runtime.Time);
            if (!invalidOnly || !described["valid"]!.GetValue<bool>())
            {
                data.Add((JsonNode)described);
            }
        }

        return new AcmeAdminResult(StatusCodes.Status200OK, new JsonObject { ["data"] = data });
    }

    public async Task<AcmeAdminResult> FindAsync(ConfigSnapshot snapshot, string host)
    {
        if (FindPlugin(snapshot) is not { } config)
        {
            return new AcmeAdminResult(StatusCodes.Status404NotFound);
        }

        var (certKey, error) = await AcmeCertKeys.LoadAsync(Runtime.Context(snapshot), config, host, CancellationToken.None);
        if (error is not null)
        {
            return AcmeAdminResult.Message(StatusCodes.Status500InternalServerError, error);
        }

        return certKey is null
            ? AcmeAdminResult.Message(StatusCodes.Status404NotFound, "Certificate for host " + host + "not found in storage")
            : new AcmeAdminResult(StatusCodes.Status200OK, new JsonObject { ["data"] = AcmeCertificateInfo.Describe(certKey.Cert, Runtime.Time) });
    }

    private static AcmeConfig? FindPlugin(ConfigSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var plugin = snapshot.Plugins.Items.FirstOrDefault(static instance => instance.Name == AcmeSchema.Name);
        return plugin?.Config.Deserialize(TrafficJsonContext.Default.AcmeConfig);
    }

    private static bool IsTrue(JsonNode? value) => value switch
    {
        JsonValue flag when flag.GetValueKind() == JsonValueKind.True => true,
        JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>() == "true",
        _ => false,
    };

    private static bool IsLuaTruthy(JsonNode? value, bool present) =>
        present && value?.GetValueKind() is not (JsonValueKind.False or JsonValueKind.Null);
}
