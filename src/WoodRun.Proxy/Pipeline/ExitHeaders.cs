using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace WoodRun.Proxy.Pipeline;

internal static class ExitHeaders
{
    public const string ContentType = "Content-Type";

    private const string TransferEncoding = "Transfer-Encoding";

    public static void Apply(IHeaderDictionary target, IEnumerable<KeyValuePair<string, string>>? headers)
    {
        HashSet<string>? seen = null;
        foreach (var (name, value) in headers ?? [])
        {
            if (string.Equals(name, TransferEncoding, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            seen ??= new(StringComparer.OrdinalIgnoreCase);
            target[name] = seen.Add(name) ? value : StringValues.Concat(target[name], value);
        }
    }
}
