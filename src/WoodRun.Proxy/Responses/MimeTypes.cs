namespace WoodRun.Proxy.Responses;

internal static class MimeTypes
{
    public const string Json = "application/json; charset=utf-8";
    public const string Html = "text/html; charset=utf-8";
    public const string Xml = "application/xml; charset=utf-8";
    public const string Plain = "text/plain; charset=utf-8";
    public const string Grpc = "application/grpc";
    public const string JsonPlain = "application/json";

    private static readonly Dictionary<string, string> _byMediaType = new(StringComparer.Ordinal)
    {
        ["application/grpc"] = "",
        ["text/html"] = Html,
        ["application/json"] = Json,
        ["text/plain"] = Plain,
        ["application/xml"] = Xml,
        ["application"] = Json,
        ["text"] = Plain,
    };

    public static string Find(string mediaType)
    {
        var parts = mediaType.Split(';', 2)[0].Trim().Split('/', 3);
        if (parts.Length < 2)
        {
            return Json;
        }

        var full = parts.Length == 2 ? parts[0] + "/" + parts[1] : mediaType.Split(';', 2)[0].Trim();
        var found = parts[1] == "*" ? parts[0] == "*" ? Json : _byMediaType.GetValueOrDefault(parts[0]) : _byMediaType.GetValueOrDefault(full);
        return found ?? Json;
    }
}
