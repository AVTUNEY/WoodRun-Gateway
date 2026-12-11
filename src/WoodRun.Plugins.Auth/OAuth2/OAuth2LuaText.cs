namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2LuaText
{
    public static string Strip(string? value) => value is null ? "" : value.Trim(' ', '\t', '\n', '\v', '\f', '\r');

    public static List<string> Words(string value)
    {
        var words = new List<string>();
        var start = -1;
        for (var index = 0; index <= value.Length; index++)
        {
            var isSpace = index == value.Length || IsSpace(value[index]);
            if (!isSpace && start < 0)
            {
                start = index;
            }
            else if (isSpace && start >= 0)
            {
                words.Add(value[start..index]);
                start = -1;
            }
        }

        return words;
    }

    public static bool Contains(IReadOnlyList<string>? items, string? value)
    {
        if (items is null || value is null)
        {
            return false;
        }

        foreach (var item in items)
        {
            if (item == value)
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsSpace(char character) => character is ' ' or '\t' or '\n' or '\v' or '\f' or '\r';
}
