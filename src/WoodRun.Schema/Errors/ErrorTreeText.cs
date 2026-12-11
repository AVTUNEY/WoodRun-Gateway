using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Errors;

internal static class ErrorTreeText
{
    private const string Separator = "; ";
    private const string KeySeparator = ": ";

    public static string? Format(ErrorTree? tree)
    {
        if (tree is null || tree.IsEmpty)
        {
            return null;
        }

        var messages = new List<string>();
        AddEntityMessages(tree, messages);
        AddSequenceMessages(tree, messages);
        AddFieldMessages(tree, messages);
        return LuaFormat.Format(ValidationMessages.Error, string.Join(Separator, messages));
    }

    private static void AddEntityMessages(ErrorTree tree, List<string> messages)
    {
        switch (tree[ErrorTree.EntityKey])
        {
            case ErrorTree entity:
                messages.AddRange(entity.Entries.Select(static entry => Describe(entry.Value)));
                break;
            case ErrorMessage message:
                messages.Add(message.Text);
                break;
        }
    }

    private static void AddSequenceMessages(ErrorTree tree, List<string> messages)
    {
        var length = tree.SequenceLength();
        for (var index = 1; index <= length; index++)
        {
            messages.Add(Describe(tree[index]!));
        }
    }

    private static void AddFieldMessages(ErrorTree tree, List<string> messages)
    {
        foreach (var entry in tree.Entries)
        {
            if (entry.Key.IsIndex || entry.Key.Name == ErrorTree.EntityKey)
            {
                continue;
            }

            messages.Add(entry.Key.Name + KeySeparator + Describe(entry.Value));
        }
    }

    private static string Describe(ErrorValue value) => value switch
    {
        ErrorMessage message => message.Text,
        ErrorTree nested => Format(nested) ?? "",
        _ => "",
    };
}
