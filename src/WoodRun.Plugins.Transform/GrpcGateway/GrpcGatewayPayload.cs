using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Core.Protobuf;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewayPayload
{
    private const string WholeBody = "*";
    private const string DecodeError = "decode json err: ";
    private const string BodyNotTable = "body must be a table";
    private const string EncodeFailed = "failed to encode payload";

    public static (byte[]? Frame, string? Error, string? EncodeError) Build(ProtoSchema schema, GrpcGatewayEndpoint endpoint, JsonObject payload, ReadOnlySpan<byte> body, QueryArgs query)
    {
        if (endpoint.BodyVariable is { } bodyVariable)
        {
            if (body.Length > 0 && MergeBody(payload, bodyVariable, body) is { } error)
            {
                return (null, error, null);
            }
        }
        else
        {
            GrpcGatewayQueryArgs.Apply(schema, payload, query, endpoint.InputType);
        }

        var encoded = schema.Encode(endpoint.InputType, payload);
        return encoded.Bytes is { } bytes
            ? (GrpcFrames.Frame(GrpcFrames.MessageFlag, bytes), null, null)
            : (null, EncodeFailed, encoded.Error);
    }

    private static string? MergeBody(JsonObject payload, string bodyVariable, ReadOnlySpan<byte> body)
    {
        var decoded = CjsonText.DecodeByteStrings(body);
        if (!decoded.IsValid)
        {
            return string.Concat(DecodeError, decoded.Error);
        }

        if (bodyVariable != WholeBody)
        {
            payload[bodyVariable] = decoded.Value;
            return null;
        }

        switch (decoded.Value)
        {
            case JsonObject members:
                var pairs = new KeyValuePair<string, JsonNode?>[members.Count];
                ((ICollection<KeyValuePair<string, JsonNode?>>)members).CopyTo(pairs, 0);
                members.Clear();
                foreach (var (key, value) in pairs)
                {
                    payload[key] = value;
                }

                return null;
            case JsonArray:
                return null;
            default:
                return BodyNotTable;
        }
    }
}
