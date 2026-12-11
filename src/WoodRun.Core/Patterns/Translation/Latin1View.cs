using System.Text;
using System.Text.Unicode;

namespace WoodRun.Core.Patterns.Translation;

internal static class Latin1View
{
    private const string BytesPrefix = "bytes:";

    public static string FromText(string text) => Encoding.Latin1.GetString(Encoding.UTF8.GetBytes(text));

    public static string ToText(string latin1)
    {
        var bytes = Encoding.Latin1.GetBytes(latin1);
        return Utf8.IsValid(bytes) ? Encoding.UTF8.GetString(bytes) : BytesPrefix + Convert.ToHexStringLower(bytes);
    }
}
