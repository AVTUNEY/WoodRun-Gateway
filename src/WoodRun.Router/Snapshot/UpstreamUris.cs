namespace WoodRun.Router.Snapshot;

public static class UpstreamUris
{
    public static string SanitizePostfix(string postfix) => postfix switch
    {
        "" => postfix,
        "." or ".." => "",
        _ when postfix.StartsWith("./", StringComparison.Ordinal) => postfix[2..],
        _ when postfix.StartsWith("../", StringComparison.Ordinal) => postfix[3..],
        _ => postfix,
    };

    public static string ForRequest(string uri, string? prefix, string? upstreamPath, bool stripPath)
    {
        ArgumentNullException.ThrowIfNull(uri);
        var requestPrefix = prefix ?? "/";
        var postfix = SanitizePostfix(requestPrefix.Length < uri.Length ? uri[requestPrefix.Length..] : "");
        return V0(stripPath, postfix, uri, upstreamPath ?? "/");
    }

    public static string V0(bool stripPath, string postfix, string requestUri, string upstreamBase)
    {
        ArgumentNullException.ThrowIfNull(postfix);
        ArgumentNullException.ThrowIfNull(requestUri);
        ArgumentNullException.ThrowIfNull(upstreamBase);
        if (upstreamBase.EndsWith('/'))
        {
            return stripPath ? StrippedWithSlashBase(postfix, requestUri, upstreamBase) : upstreamBase + requestUri[1..];
        }

        if (stripPath)
        {
            return postfix switch
            {
                "" => requestUri.Length > 1 && requestUri.EndsWith('/') ? upstreamBase + "/" : upstreamBase,
                ['/', ..] => upstreamBase + postfix,
                _ => upstreamBase + "/" + postfix,
            };
        }

        return requestUri == "/" ? upstreamBase : upstreamBase + requestUri;
    }

    private static string StrippedWithSlashBase(string postfix, string requestUri, string upstreamBase)
    {
        if (postfix.Length == 0)
        {
            if (upstreamBase == "/")
            {
                return "/";
            }

            return requestUri.EndsWith('/') ? upstreamBase : upstreamBase[..^1];
        }

        return postfix[0] == '/' ? upstreamBase[..^1] + postfix : upstreamBase + postfix;
    }
}
