using System.Buffers;
using System.Text.Json;
using WoodRun.Core.Entities;
using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionAuthentication
{
    public const string AuthenticatedGroupsKey = "authenticated_groups";

    private const string AuthenticatedGroupsHeader = "X-Authenticated-Groups";
    private const string GroupSeparator = ", ";

    public static void Apply(PluginContext context, Consumer consumer, string? credentialId, IReadOnlyList<string>? groups)
    {
        if (groups is not null)
        {
            context.ServiceRequest.SetHeader(AuthenticatedGroupsHeader, string.Join(GroupSeparator, groups));
            context.Shared[AuthenticatedGroupsKey] = groups;
        }
        else
        {
            context.ServiceRequest.ClearHeader(AuthenticatedGroupsHeader);
        }

        var credential = credentialId is null ? null : new Credential(credentialId, consumer.Id, Json(credentialId, consumer.Id));
        ConsumerHeaders.Authenticate(context, consumer, credential, credentialId);
    }

    private static JsonElement Json(string id, string consumerId)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("id", id);
            writer.WriteString("consumer_id", consumerId);
            writer.WriteEndObject();
        }

        var reader = new Utf8JsonReader(buffer.WrittenSpan);
        return JsonElement.ParseValue(ref reader);
    }
}
