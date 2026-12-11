using System.Globalization;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapClient
{
    private const string InvalidEncoding = "Invalid LDAP message encoding: ";

    private long _messageId = 1;

    public async Task<LdapOperationResult> BindAsync(Stream stream, byte[] who, byte[] password, CancellationToken cancellationToken)
    {
        var messageId = Interlocked.Increment(ref _messageId) - 1;
        await stream.WriteAsync(LdapRequests.Bind(messageId, who, password), cancellationToken);
        var payload = await LdapMessageReader.ReadAsync(stream, cancellationToken);
        return Interpret(payload, LdapOperations.BindResponse);
    }

    public async Task<LdapOperationResult> StartTlsAsync(Stream stream, CancellationToken cancellationToken)
    {
        var messageId = Interlocked.Increment(ref _messageId);
        await stream.WriteAsync(LdapRequests.StartTls(messageId), cancellationToken);
        var payload = await LdapMessageReader.ReadAsync(stream, cancellationToken);
        return Interpret(payload, LdapOperations.ExtendedResponse);
    }

    private static LdapOperationResult Interpret(byte[] payload, int expectedOperation)
    {
        if (LdapResultParser.Parse(payload, out var result) is { } error)
        {
            return LdapOperationResult.Failure(string.Concat(InvalidEncoding, error));
        }

        if (result.ProtocolOperation != expectedOperation)
        {
            return LdapOperationResult.Failure(string.Create(CultureInfo.InvariantCulture, $"Received incorrect Op in packet: {result.ProtocolOperation}, expected {expectedOperation}"));
        }

        return result.ResultCode == 0 ? LdapOperationResult.Success : LdapOperationResult.Failure(LdapResultCodes.Describe(result));
    }
}
