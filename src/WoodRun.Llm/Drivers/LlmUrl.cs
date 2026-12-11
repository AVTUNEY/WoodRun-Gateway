using System.Globalization;
using WoodRun.Core.Tools;

namespace WoodRun.Llm.Drivers;

public sealed record LlmUrl(string Scheme, string Host, int? Port, string? Path)
{
    public static LlmUrl Parse(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        var parsed = SocketUrl.Parse(url);
        var port = int.TryParse(parsed?.Port, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : (int?)null;
        return new LlmUrl(parsed?.Scheme ?? "", parsed?.Host ?? "", port, parsed?.Path);
    }
}
