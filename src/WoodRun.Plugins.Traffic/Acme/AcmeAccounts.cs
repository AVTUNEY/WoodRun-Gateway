using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeAccounts
{
    private const string DirectorySuffix = "/directory";

    public static string Name(AcmeConfig config) =>
        AcmeReservedWords.AccountKeyPrefix + config.ApiUri + ":" + Convert.ToBase64String(Encoding.UTF8.GetBytes(config.AccountEmail));

    public static async Task<string?> CreateAsync(AcmeContext context, AcmeConfig config, CancellationToken cancellationToken)
    {
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            return error;
        }

        var name = Name(config);
        var existing = await storage.GetAsync(name, cancellationToken);
        if (existing.Error is not null || existing.Value is not null)
        {
            return existing.Error;
        }

        var key = AcmeKeys.CreateRsa(AcmeKeys.AccountKeyBits);
        if (config.AccountKey is { } configured)
        {
            var (loaded, keyError) = AcmeAccountKeys.Find(context.Snapshot, configured);
            if (loaded is null)
            {
                return keyError;
            }

            key = loaded;
        }

        return await storage.SetAsync(name, CjsonText.Encode(new JsonObject { ["key"] = key }), null, cancellationToken);
    }

    public static async Task<(AcmeClient? Client, string? Error)> NewClientAsync(AcmeContext context, AcmeConfig config, CancellationToken cancellationToken)
    {
        var (storage, error) = await context.StorageAsync(config, cancellationToken);
        if (storage is null)
        {
            return (null, error);
        }

        var account = await context.Runtime.Cache.GetAsync(Name(config), storage, DeserializeAccount, cancellationToken);
        if (account.Error is not null)
        {
            return (null, account.Error);
        }

        if (account.Value is not { } accountKey)
        {
            return (null, "account " + config.AccountEmail + " not found in storage");
        }

        return AcmeClient.Create(Options(context.Runtime, config, accountKey), storage, context.Runtime);
    }

    private static AcmeClientOptions Options(AcmeRuntime runtime, AcmeConfig config, string accountKey) => new()
    {
        AccountEmail = config.AccountEmail,
        AccountKey = accountKey,
        ApiUri = DirectoryUrl(config.ApiUri),
        EabKid = config.EabKid,
        EabHmacKey = config.EabHmacKey,
        PreferredChain = config.PreferredChain,
        ChallengeStart = runtime.IsHybridMode ? cancellationToken => WaitForPropagationAsync(runtime, cancellationToken) : null,
    };

    private static async Task<bool> WaitForPropagationAsync(AcmeRuntime runtime, CancellationToken cancellationToken)
    {
        var wait = runtime.Services.DbUpdateFrequency * 2;
        AcmeLog.WaitingForPropagation(runtime.Logger, wait);
        await Task.Delay(TimeSpan.FromSeconds(wait), runtime.Time, cancellationToken);
        return true;
    }

    private static string DirectoryUrl(string url)
    {
        if (url.EndsWith(DirectorySuffix, StringComparison.Ordinal))
        {
            return url;
        }

        return (url.EndsWith('/') ? url : url + "/") + "directory";
    }

    private static AcmeCached<string> DeserializeAccount(string text) =>
        AcmeJson.Text(AcmeJson.TryParse(text), "key") is { } key ? new AcmeCached<string>(key, null) : AcmeCached<string>.Failed("key found in account");
}
