using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace WoodRun.Proxy.Timing;

public sealed class RequestDebugAccess(string token)
{
    internal bool Matches(string? candidate) =>
        candidate is not null && CryptographicOperations.FixedTimeEquals(
            MemoryMarshal.AsBytes(candidate.AsSpan()), MemoryMarshal.AsBytes(token.AsSpan()));
}
