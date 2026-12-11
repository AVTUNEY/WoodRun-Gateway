using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionCookies
{
    public static string? Find(IHeaderDictionary headers, string name)
    {
        foreach (var line in headers.Cookie)
        {
            if (line is not null && Find(line, name) is { } value)
            {
                return value;
            }
        }

        return null;
    }

    public static StringValues Merge(StringValues cookies, string name, string cookie)
    {
        var count = cookies.Count;
        if (count == 0)
        {
            return cookie;
        }

        for (var index = 0; index < count; index++)
        {
            if (IsNamed(cookies[index], name))
            {
                var replaced = cookies.ToArray();
                replaced[index] = cookie;
                return new StringValues(replaced);
            }
        }

        var appended = new string?[count + 1];
        for (var index = 0; index < count; index++)
        {
            appended[index] = cookies[index];
        }

        appended[count] = cookie;
        return new StringValues(appended);
    }

    private static bool IsNamed(string? cookie, string name) =>
        cookie is not null && cookie.Length > name.Length && cookie[name.Length] == '=' && cookie.StartsWith(name, StringComparison.Ordinal);

    private static string? Find(string line, string name)
    {
        var start = 0;
        var end = line.Length;
        while (start < end)
        {
            if (end - start >= name.Length && string.Compare(line, start, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) == 0)
            {
                var position = Skip(line, start + name.Length, end);
                if (position < end && line[position] == '=')
                {
                    position = Skip(line, position + 1, end);
                    var last = line.IndexOf(';', position);
                    return line[position..(last < 0 ? end : last)];
                }
            }

            start = NextPair(line, start, end);
        }

        return null;
    }

    private static int NextPair(string line, int start, int end)
    {
        while (start < end)
        {
            var character = line[start++];
            if (character is ';' or ',')
            {
                break;
            }
        }

        return Skip(line, start, end);
    }

    private static int Skip(string line, int position, int end)
    {
        while (position < end && line[position] == ' ')
        {
            position++;
        }

        return position;
    }
}
