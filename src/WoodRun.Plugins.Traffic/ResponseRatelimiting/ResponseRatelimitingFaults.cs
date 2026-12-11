namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal static class ResponseRatelimitingFaults
{
    public static bool IsStorageFault(Exception exception) =>
        exception is IOException or System.Net.Sockets.SocketException or TimeoutException or OperationCanceledException or System.Data.Common.DbException;
}
