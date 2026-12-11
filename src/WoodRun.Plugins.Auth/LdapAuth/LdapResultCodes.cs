using System.Collections.Frozen;
using System.Globalization;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapResultCodes
{
    private static readonly FrozenDictionary<long, string> _messages = new Dictionary<long, string>
    {
        [1] = "Initialization of LDAP library failed.",
        [4] = "Size limit exceeded.",
        [13] = "Confidentiality required",
        [32] = "No such object",
        [34] = "Invalid DN",
        [49] = "The supplied credential is invalid.",
    }.ToFrozenDictionary();

    public static string Describe(LdapResult result)
    {
        var error = _messages.TryGetValue(result.ResultCode, out var known)
            ? known
            : string.Concat("Unknown error occurred (code: ", result.ResultCode.ToString(CultureInfo.InvariantCulture), ")");
        return string.Concat("\n  Error: ", error, "\n  Details: ", result.DiagnosticMessage);
    }
}
