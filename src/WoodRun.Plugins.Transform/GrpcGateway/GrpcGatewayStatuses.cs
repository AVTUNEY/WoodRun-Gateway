using System.Collections.Frozen;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewayStatuses
{
    public const int Unmapped = 500;

    private static readonly FrozenDictionary<int, int> _httpStatuses = new Dictionary<int, int>
    {
        [0] = 200,
        [1] = 499,
        [2] = 500,
        [3] = 400,
        [4] = 504,
        [5] = 404,
        [6] = 409,
        [7] = 403,
        [16] = 401,
        [8] = 429,
        [9] = 400,
        [10] = 409,
        [11] = 400,
        [12] = 500,
        [13] = 500,
        [14] = 503,
        [15] = 500,
    }.ToFrozenDictionary();

    public static bool TryMap(int grpcStatus, out int httpStatus) => _httpStatuses.TryGetValue(grpcStatus, out httpStatus);
}
