using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Clustering;

public static class ClusterProtocol
{
    public const string Path = "/v1/outlet";
    public const string NodeIdArgument = "node_id";
    public const string NodeHostnameArgument = "node_hostname";
    public const string NodeVersionArgument = "node_version";
    public const string TypeField = "type";
    public const string BasicInfoType = "basic_info";
    public const string ReconfigureType = "reconfigure";
    public const string PingType = "ping";
    public const string PongType = "pong";
    public const string ConfigHashField = "config_hash";

    public static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan PingWait = TimeSpan.FromSeconds(45);
    public static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(5);

    public static byte[] Encode(JsonObject message)
    {
        ArgumentNullException.ThrowIfNull(message);
        using var buffer = new MemoryStream();
        using (var gzip = new GZipStream(buffer, CompressionLevel.Fastest, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(message.ToJsonString()));
        }

        return buffer.ToArray();
    }

    public static JsonObject? Decode(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        try
        {
            using var gzip = new GZipStream(new MemoryStream(payload), CompressionMode.Decompress);
            return JsonNode.Parse(gzip) as JsonObject;
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException)
        {
            return null;
        }
    }

    public static string? TypeOf(JsonObject message) =>
        message[TypeField] is JsonValue value && value.TryGetValue<string>(out var type) ? type : null;
}
