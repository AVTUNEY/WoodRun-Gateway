using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers.Gemini;

public sealed class GeminiIdentity(GcpServiceAccount account, LlmHttp http, TimeProvider time) : ILlmIdentity
{
    private GcpAccessToken? _token;

    public GcpServiceAccount Account { get; } = account;

    public async ValueTask<LlmResult<string>> TokenAsync(CancellationToken cancellationToken)
    {
        var current = Volatile.Read(ref _token);
        if (current is not null && !current.NeedsRefresh(time.GetUtcNow()))
        {
            return LlmResults.Ok(current.Value);
        }

        var minted = await GcpAccessTokens.MintAsync(Account, http, time, cancellationToken);
        if (!minted.IsSuccess)
        {
            return LlmResults.Fail<string>(minted.Error!);
        }

        Volatile.Write(ref _token, minted.Value);
        return LlmResults.Ok(minted.Value!.Value);
    }
}
