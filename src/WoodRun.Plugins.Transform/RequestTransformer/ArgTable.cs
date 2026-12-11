using System.Text;
using WoodRun.Pdk.Requests;
using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed class ArgTable
{
    private readonly List<KeyValuePair<string, ArgValue>> _entries = [];

    public static ArgTable From(QueryArgs args)
    {
        var table = new ArgTable();
        foreach (var argument in args.Arguments)
        {
            var value = argument.Value is null ? ArgValue.Flag : ArgValue.Text(argument.Value);
            table.Set(argument.Name, table.Get(argument.Name) is { } existing ? existing.Append(value) : value);
        }

        return table;
    }

    public bool IsEmpty => _entries.Count == 0;

    public ArgValue? Get(string name) => _entries.Find(entry => entry.Key == name) is { Key: not null } found ? found.Value : null;

    public void Set(string name, ArgValue value)
    {
        var index = _entries.FindIndex(entry => entry.Key == name);
        if (index < 0)
        {
            _entries.Add(new(name, value));
            return;
        }

        _entries[index] = new(name, value);
    }

    public bool SetText(IReadOnlyList<TransformEntry> entries, TemplateEnvironment environment, bool replace)
    {
        var changed = false;
        foreach (var entry in entries)
        {
            if ((Get(entry.Name) is not null) == replace)
            {
                Set(entry.Name, ArgValue.Text(entry.Render(environment) ?? ""));
                changed = true;
            }
        }

        return changed;
    }

    public void Remove(string name) => _entries.RemoveAll(entry => entry.Key == name);

    public bool Rename(string oldName, string newName)
    {
        if (oldName == newName || Get(oldName) is not { } value)
        {
            return false;
        }

        Remove(oldName);
        Set(newName, value);
        return true;
    }

    public void Append(string name, string value)
    {
        var text = ArgValue.Text(value);
        Set(name, Get(name) switch
        {
            { IsList: true } list => list.Append(text),
            { Value: not null } single => single.Append(text),
            _ => text.AsList(),
        });
    }

    public string Encode(bool sorted)
    {
        var parts = _entries.Select(static entry => entry.Value.Encode(entry.Key)).Where(static part => part.Length > 0).ToList();
        if (sorted)
        {
            parts.Sort(StringComparer.Ordinal);
        }

        return string.Join('&', parts);
    }

    public static string Escape(string text)
    {
        var output = new StringBuilder(text.Length);
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            if (char.IsAsciiLetterOrDigit((char)value) || value is (byte)'-' or (byte)'.' or (byte)'_' or (byte)'~')
            {
                output.Append((char)value);
                continue;
            }

            output.Append('%').Append(value.ToString("X2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return output.ToString();
    }
}
