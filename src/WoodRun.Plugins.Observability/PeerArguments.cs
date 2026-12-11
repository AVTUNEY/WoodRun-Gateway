namespace WoodRun.Plugins.Observability;

internal static class PeerArguments
{
    public static string? Check(string method, string? host, int? port)
    {
        if (host is null)
        {
            return $"bad argument #1 to '{method}' (string expected, got nil)";
        }

        return port is null ? $"bad argument #2 to '{method}' (number expected, got nil)" : null;
    }

    public static string ConnectFailed(string? host, int? port, string error) =>
        $"failed to connect to {LuaValueText.Format(host)}:{LuaValueText.Format(port)}: {error}";
}
