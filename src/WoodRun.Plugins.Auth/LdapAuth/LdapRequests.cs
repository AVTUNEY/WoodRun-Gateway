namespace WoodRun.Plugins.Auth.LdapAuth;

internal static class LdapRequests
{
    private const int ProtocolVersion = 3;
    private const int SimpleAuthenticationTag = 0;
    private const int RequestNameTag = 0;

    private static ReadOnlySpan<byte> StartTlsName => "1.3.6.1.4.1.1466.20037"u8;

    public static byte[] Bind(long messageId, ReadOnlySpan<byte> who, ReadOnlySpan<byte> password)
    {
        var authentication = Asn1Writer.PutObject(SimpleAuthenticationTag, Asn1Classes.ContextSpecific, constructed: false, password);
        byte[] request = [.. Asn1Writer.EncodeInteger(ProtocolVersion), .. Asn1Writer.EncodeOctetString(who), .. authentication];
        return Message(messageId, LdapOperations.BindRequest, request);
    }

    public static byte[] StartTls(long messageId)
    {
        var name = Asn1Writer.PutObject(RequestNameTag, Asn1Classes.ContextSpecific, constructed: false, StartTlsName);
        return Message(messageId, LdapOperations.ExtendedRequest, name);
    }

    private static byte[] Message(long messageId, int operation, byte[] request)
    {
        byte[] message = [.. Asn1Writer.EncodeInteger(messageId), .. Asn1Writer.PutObject(operation, Asn1Classes.Application, constructed: true, request)];
        return Asn1Writer.EncodeSequence(message);
    }
}
