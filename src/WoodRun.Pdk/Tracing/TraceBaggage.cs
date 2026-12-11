namespace WoodRun.Pdk.Tracing;

internal static class TraceBaggage
{
    public static void Add(TraceContext context, string prefix, List<KeyValuePair<string, string>> headers)
    {
        if (context.Baggage is null)
        {
            return;
        }

        foreach (var (key, value) in context.Baggage)
        {
            headers.Add(new(string.Concat(prefix, key), Uri.EscapeDataString(value)));
        }
    }
}
