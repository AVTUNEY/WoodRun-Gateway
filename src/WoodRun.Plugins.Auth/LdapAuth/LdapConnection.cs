using System.Net.Sockets;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapConnection(TcpClient client) : IDisposable
{
    public Stream Stream { get; set; } = client.GetStream();

    public long IdleUntil { get; set; }

    public bool HasPendingInput()
    {
        try
        {
            return client.Client.Poll(0, SelectMode.SelectRead);
        }
        catch (Exception exception) when (exception is SocketException or ObjectDisposedException)
        {
            return true;
        }
    }

    public void Dispose()
    {
        Stream.Dispose();
        client.Dispose();
    }
}
