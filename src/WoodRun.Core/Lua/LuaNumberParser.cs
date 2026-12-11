using System.Text;

namespace WoodRun.Core.Lua;

internal static class LuaNumberParser
{
    private const string Whitespace = " \t\n\v\f\r";
    private const int MaximumStackLength = 256;

    public static bool TryParse(string text, out double value)
    {
        value = 0;
        var trimmed = text.AsSpan().Trim(Whitespace);
        if (trimmed.Length == 0 || trimmed.ContainsAnyExceptInRange((char)0, (char)0x7F))
        {
            return false;
        }

        var bytes = trimmed.Length <= MaximumStackLength ? stackalloc byte[trimmed.Length] : new byte[trimmed.Length];
        Encoding.ASCII.GetBytes(trimmed, bytes);
        return CNumberScanner.Scan(bytes, out value, allowSpecial: false) == bytes.Length;
    }
}
