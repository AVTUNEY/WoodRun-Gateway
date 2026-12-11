using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Responses;

public readonly struct ServiceResponse(PluginContext context)
{
    public int? Status => context.UpstreamResponse is { } upstream ? (int)upstream.StatusCode : null;

    public string? GetHeader(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (context.UpstreamResponse is not { } upstream)
        {
            return null;
        }

        if (upstream.Headers.NonValidated.TryGetValues(name, out var values) || upstream.Content.Headers.NonValidated.TryGetValues(name, out values))
        {
            foreach (var value in values)
            {
                return value;
            }
        }

        return null;
    }

    public byte[]? GetRawBody() => context.BufferedBody;
}
