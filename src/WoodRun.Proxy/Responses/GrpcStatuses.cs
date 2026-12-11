using System.Collections.Frozen;
using System.Globalization;

namespace WoodRun.Proxy.Responses;

internal static class GrpcStatuses
{
    public const string StatusHeader = "grpc-status";
    public const string MessageHeader = "grpc-message";

    private const int Unknown = 2;

    private static readonly FrozenDictionary<int, int> _byHttpStatus = new Dictionary<int, int>
    {
        [200] = 0,
        [400] = 3,
        [401] = 16,
        [403] = 7,
        [404] = 5,
        [409] = 6,
        [429] = 8,
        [499] = 1,
        [500] = 13,
        [501] = 12,
        [503] = 14,
        [504] = 4,
    }.ToFrozenDictionary();

    private static readonly string[] _names =
    [
        "OK", "Canceled", "Unknown", "InvalidArgument", "DeadlineExceeded", "NotFound", "AlreadyExists", "PermissionDenied",
        "ResourceExhausted", "FailedPrecondition", "Aborted", "OutOfRange", "Unimplemented", "Internal", "Unavailable", "DataLoss",
        "Unauthenticated",
    ];

    public static int ForHttp(int status) => status switch
    {
        _ when _byHttpStatus.TryGetValue(status, out var mapped) => mapped,
        >= 500 and <= 599 => _byHttpStatus[500],
        >= 400 and <= 499 => _byHttpStatus[400],
        >= 200 and <= 299 => _byHttpStatus[200],
        _ => Unknown,
    };

    public static string Text(int grpcStatus) => grpcStatus.ToString(CultureInfo.InvariantCulture);

    public static string Name(int grpcStatus) => _names[grpcStatus];
}
