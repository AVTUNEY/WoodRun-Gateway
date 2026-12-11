namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapResultParser
{
    private const string MessageIdNotInteger = "message id should be an integer value";
    private const string ResultCodeNotNumber = "result code should be an enumerated value";
    private const string MatchedDnNotString = "matched dn should be an octet string";
    private const string DiagnosticNotString = "diagnostic message should be an octet string";

    public static string? Parse(ReadOnlySpan<byte> der, out LdapResult result)
    {
        result = default;
        var error = Asn1Reader.Decode(der, 0, out var offset, out var id);
        if (error is not null)
        {
            return error;
        }

        if (id.Number is not { } messageId)
        {
            return MessageIdNotInteger;
        }

        error = Asn1Reader.ReadHeader(der, offset, out var operation);
        if (error is not null)
        {
            return error;
        }

        error = Asn1Reader.Decode(der, operation.ContentOffset, out offset, out var code);
        if (error is not null)
        {
            return error;
        }

        if (code.Number is not { } resultCode)
        {
            return ResultCodeNotNumber;
        }

        error = ParseMessages(der, offset, out var matchedDn, out var diagnostic);
        if (error is null)
        {
            result = new LdapResult(messageId, operation.Tag, resultCode, matchedDn, diagnostic);
        }

        return error;
    }

    private static string? ParseMessages(ReadOnlySpan<byte> der, int offset, out string matchedDn, out string diagnostic)
    {
        matchedDn = "";
        diagnostic = "";
        var error = Asn1Reader.Decode(der, offset, out offset, out var matched);
        if (error is not null)
        {
            return error;
        }

        if (matched.Text is not { } matchedText)
        {
            return MatchedDnNotString;
        }

        error = Asn1Reader.Decode(der, offset, out _, out var message);
        if (error is not null)
        {
            return error;
        }

        if (message.Text is not { } messageText)
        {
            return DiagnosticNotString;
        }

        matchedDn = matchedText;
        diagnostic = messageText;
        return null;
    }
}
