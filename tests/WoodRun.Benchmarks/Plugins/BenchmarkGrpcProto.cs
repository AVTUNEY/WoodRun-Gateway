using System.Text;

namespace WoodRun.Benchmarks.Plugins;

internal static class BenchmarkGrpcProto
{
    public const string MethodPath = "/bench.Bench/Ping";

    private const string Source = """
        syntax = "proto3";
        package bench;
        import "google/api/annotations.proto";
        service Bench {
          rpc Ping(PingRequest) returns (PingReply) {
            option (google.api.http) = { get: "/" };
          }
        }
        message PingRequest { string name = 1; }
        message PingReply { string message = 1; bool ok = 2; }
        """;

    public static byte[] PingReplyFrame { get; } = Frame([0x0A, 0x04, .. "pong"u8, 0x10, 0x01]);

    public static byte[] PingRequestText { get; } = Encoding.ASCII.GetBytes(Convert.ToBase64String(Frame([0x0A, 0x05, .. "bench"u8])));

    public static string Write(string directory)
    {
        var path = System.IO.Path.Combine(directory, "bench.proto");
        File.WriteAllText(path, Source);
        return path;
    }

    private static byte[] Frame(byte[] message) =>
        [0, (byte)(message.Length >> 24), (byte)(message.Length >> 16), (byte)(message.Length >> 8), (byte)message.Length, .. message];
}
