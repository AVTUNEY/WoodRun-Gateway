namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapAsciiText
{
    public static string Lower(string value) =>
        string.Create(value.Length, value, static (destination, source) =>
        {
            for (var index = 0; index < source.Length; index++)
            {
                destination[index] = char.IsAsciiLetterUpper(source[index]) ? char.ToLowerInvariant(source[index]) : source[index];
            }
        });
}
