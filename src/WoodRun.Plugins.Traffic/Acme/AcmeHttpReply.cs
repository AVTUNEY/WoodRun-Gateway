using System.Net.Http.Headers;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed record AcmeHttpReply(int Status, string Body, HttpResponseHeaders? Headers, HttpContentHeaders? ContentHeaders)
{
    public string? Header(string name)
    {
        if (Headers?.TryGetValues(name, out var values) == true || ContentHeaders?.TryGetValues(name, out values) == true)
        {
            return values.FirstOrDefault();
        }

        return null;
    }

    public IReadOnlyList<string> HeaderValues(string name) =>
        Headers?.TryGetValues(name, out var values) == true ? [.. values] : [];

    public string? ContentType => ContentHeaders?.ContentType?.ToString();
}
