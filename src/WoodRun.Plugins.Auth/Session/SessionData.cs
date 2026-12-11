using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Auth.Session;

internal sealed class SessionData
{
    private const int DataPosition = 0;
    private const int AudiencePosition = 1;
    private const int SubjectPosition = 2;
    private const int ConsumerPosition = 0;
    private const int CredentialPosition = 1;
    private const int GroupsPosition = 2;

    private readonly JsonArray _entries;

    private SessionData(JsonArray entries, int index)
    {
        _entries = entries;
        Index = index;
    }

    public int Index { get; private set; }

    public int Count => _entries.Count;

    public static SessionData Create(string audience) => new(new JsonArray(NewEntry(audience)), 0);

    public static SessionData? Parse(ReadOnlySpan<byte> json)
    {
        try
        {
            return JsonNode.Parse(json) is JsonArray entries ? new SessionData(entries, 0) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public bool SelectAudience(string audience)
    {
        for (var index = 0; index < _entries.Count; index++)
        {
            if (Text(Entry(index), AudiencePosition) == audience)
            {
                Index = index;
                return true;
            }
        }

        _entries.Add((JsonNode)NewEntry(audience));
        Index = _entries.Count - 1;
        return false;
    }

    public string? Audience => Text(Current, AudiencePosition);

    public string? Subject
    {
        get => Text(Current, SubjectPosition);
        set => SetSubject(value);
    }

    public string? ConsumerId => Text(Current?[DataPosition] as JsonArray, ConsumerPosition);

    public string? CredentialId => Text(Current?[DataPosition] as JsonArray, CredentialPosition);

    public IReadOnlyList<string>? Groups => Current?[DataPosition] is JsonArray data && data.Count > GroupsPosition ? GroupsOf(data[GroupsPosition]) : null;

    public void SetData(string? consumerId, string? credentialId, IReadOnlyList<string>? groups)
    {
        var data = new JsonArray();
        var values = new JsonNode?[] { consumerId, credentialId, groups is null ? null : ToArray(groups) };
        var length = values[2] is not null ? 3 : values[1] is not null ? 2 : values[0] is not null ? 1 : 0;
        for (var index = 0; index < length; index++)
        {
            data.Add(values[index]);
        }

        Current![DataPosition] = data;
    }

    public void RemoveCurrent() => _entries.RemoveAt(Index);

    public IEnumerable<(string? Audience, string? Subject)> Audiences()
    {
        for (var index = 0; index < _entries.Count; index++)
        {
            yield return (Text(Entry(index), AudiencePosition), Text(Entry(index), SubjectPosition));
        }
    }

    public string Encode() => CjsonText.Encode(_entries);

    private JsonArray? Current => Entry(Index);

    private JsonArray? Entry(int index) => _entries[index] as JsonArray;

    private void SetSubject(string? subject)
    {
        var entry = Current!;
        if (subject is null)
        {
            while (entry.Count > SubjectPosition)
            {
                entry.RemoveAt(entry.Count - 1);
            }

            return;
        }

        while (entry.Count <= SubjectPosition)
        {
            entry.Add(null);
        }

        entry[SubjectPosition] = subject;
    }

    private static JsonArray NewEntry(string audience) => new(new JsonObject(), JsonValue.Create(audience));

    private static JsonArray ToArray(IReadOnlyList<string> groups)
    {
        var array = new JsonArray();
        foreach (var group in groups)
        {
            array.Add((JsonNode?)JsonValue.Create(group));
        }

        return array;
    }

    private static List<string>? GroupsOf(JsonNode? node)
    {
        if (node is not JsonArray array)
        {
            return null;
        }

        var groups = new List<string>(array.Count);
        foreach (var group in array)
        {
            if (group is JsonValue value && value.GetValueKind() == JsonValueKind.String)
            {
                groups.Add(value.GetValue<string>());
            }
        }

        return groups;
    }

    private static string? Text(JsonArray? array, int position) =>
        array is not null && array.Count > position && array[position] is JsonValue value && value.GetValueKind() == JsonValueKind.String
            ? value.GetValue<string>()
            : null;
}
