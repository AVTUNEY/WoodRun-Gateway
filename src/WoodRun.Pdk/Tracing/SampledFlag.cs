namespace WoodRun.Pdk.Tracing;

internal static class SampledFlag
{
    public static bool? Read(TraceHeaders headers, string name)
    {
        switch (headers.Value(name))
        {
            case "1" or "true":
                return true;
            case "0" or "false":
                return false;
            default:
                if (headers.Has(name))
                {
                    headers.Warn(string.Concat(name, " header invalid; ignoring."));
                }

                return null;
        }
    }
}
