using System.Globalization;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.Plugins.Logging.Syslog;

internal sealed class SyslogWriter(string socketPath, TimeProvider time)
{
    public const string Ident = "woodrun";
    public const string LinuxSocket = "/dev/log";
    public const string MacSocket = "/var/run/syslog";

    public static string DefaultSocket => OperatingSystem.IsMacOS() ? MacSocket : LinuxSocket;

    public void Write(int priority, string message)
    {
        if (!File.Exists(socketPath))
        {
            return;
        }

        var stamp = time.GetLocalNow().ToString("MMM d HH:mm:ss", CultureInfo.InvariantCulture).PadLeft(15);
        var line = string.Create(CultureInfo.InvariantCulture, $"<{priority}>{stamp} {Ident}[{Environment.ProcessId}]: {message}");
        try
        {
            using var socket = new Socket(AddressFamily.Unix, SocketType.Dgram, ProtocolType.Unspecified);
            socket.SendTo(Encoding.UTF8.GetBytes(line), new UnixDomainSocketEndPoint(socketPath));
        }
        catch (SocketException)
        {
            return;
        }
    }
}
