using System.Net;
using System.Text.Json;
using WoodRun.Balancer.Algorithms;

namespace WoodRun.Balancer.Tests;

public sealed class ConsistentHashingOracleTests
{
    private static readonly List<JsonElement> _cases = [.. File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "consistent-hashing.jsonl"))
        .Select(static line => JsonDocument.Parse(line).RootElement)];

    public static TheoryData<int> Cases() => [.. Enumerable.Range(0, _cases.Count)];

    [Theory]
    [MemberData(nameof(Cases))]
    public void Picks_the_same_address_as_the_reference_ring(int index)
    {
        var row = _cases[index];
        var targets = row.GetProperty("targets").EnumerateArray().Select(static target =>
        {
            var parsed = BalancerTarget.Parse($"{target.GetProperty("name").GetString()}:{target.GetProperty("port").GetInt32()}", target.GetProperty("weight").GetInt32())!;
            parsed.SetAddresses(target.GetProperty("addresses").EnumerateArray().Select(static address => IPAddress.Parse(address.GetString()!)));
            return parsed;
        }).ToList();
        var algorithm = new ConsistentHashingAlgorithm(targets, row.GetProperty("slots").GetInt32());
        var values = row.GetProperty("values").EnumerateArray().Select(static value => value.GetString()!).ToList();
        var expected = row.GetProperty("picks").EnumerateArray().Select(static pick => pick.GetString()).ToList();

        var actual = values.Select(value => algorithm.GetPeer(new PeerHandle(), value).Peer is { } peer ? $"{peer.Address.IpText}:{peer.Port}" : null).ToList();

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Hashes_like_the_reference_library(int index)
    {
        var row = _cases[index];
        var inputs = row.GetProperty("hash_inputs").EnumerateArray().Select(static input => input.GetString()!).ToList();
        var expected = row.GetProperty("hashes").EnumerateArray().Select(static hash => hash.GetUInt32()).ToList();

        Assert.Equal(expected, [.. inputs.Select(XxHash32.Hash)]);
    }
}
