using System.Text.Json.Nodes;

namespace WoodRun.Schema.Errors;

public sealed class ErrorTree : ErrorValue
{
    public const string EntityKey = "@entity";

    private readonly List<KeyValuePair<ErrorKey, ErrorValue>> _entries = [];

    public int Count => _entries.Count;

    public bool IsEmpty => _entries.Count == 0;

    public IReadOnlyList<KeyValuePair<ErrorKey, ErrorValue>> Entries => _entries;

    public IReadOnlyList<string> EntityErrors => GetTree(EntityKey)?.Messages() ?? [];

    public ErrorValue? this[ErrorKey key]
    {
        get => _entries.FindIndex(entry => entry.Key == key) is var position and >= 0 ? _entries[position].Value : null;
        set => Set(key, value);
    }

    public bool ContainsKey(ErrorKey key) => this[key] is not null;

    public string? GetMessage(ErrorKey key) => (this[key] as ErrorMessage)?.Text;

    public ErrorTree? GetTree(ErrorKey key) => this[key] as ErrorTree;

    public void Set(ErrorKey key, string message) => Set(key, new ErrorMessage(message));

    public void Set(ErrorKey key, ErrorValue? value)
    {
        var position = _entries.FindIndex(entry => entry.Key == key);
        if (value is null)
        {
            if (position >= 0)
            {
                _entries.RemoveAt(position);
            }

            return;
        }

        var entry = new KeyValuePair<ErrorKey, ErrorValue>(key, value);
        if (position >= 0)
        {
            _entries[position] = entry;
        }
        else
        {
            _entries.Add(entry);
        }
    }

    public void AddEntityError(string message) => AddEntityError(new ErrorMessage(message));

    public void AddEntityError(ErrorValue error)
    {
        var entity = GetTree(EntityKey);
        if (entity is null)
        {
            entity = new ErrorTree();
            Set(EntityKey, entity);
        }

        entity.Append(error);
    }

    public void Append(string message) => Append(new ErrorMessage(message));

    public void Append(ErrorValue error) => Set(SequenceLength() + 1, error);

    public int SequenceLength()
    {
        var length = 0;
        while (this[length + 1] is not null)
        {
            length++;
        }

        return length;
    }

    public IReadOnlyList<string> Messages() =>
        [.. _entries.Select(static entry => entry.Value).OfType<ErrorMessage>().Select(static message => message.Text)];

    public JsonNode ToJson() => ErrorTreeJson.Serialize(this);

    public string? ToErrorString() => ErrorTreeText.Format(this);

    public override string ToString() => ToJson().ToJsonString();
}
