using System.Net;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.Plugins.Serverless.Tests.Support;

internal static class ServerlessRawHttp
{
    private const string HeaderEnd = "\r\n\r\n";

    public static async Task<(int Status, string Body)> SendAsync(Uri proxy, string request)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, proxy.Port, token);
        var stream = client.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes(request), token);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var response = new StringBuilder();
        var buffer = new char[4096];
        while (!IsComplete(response.ToString()))
        {
            var read = await reader.ReadAsync(buffer, token);
            if (read == 0)
            {
                break;
            }

            response.Append(buffer, 0, read);
        }

        var text = response.ToString();
        var split = text.IndexOf(HeaderEnd, StringComparison.Ordinal);
        return (int.Parse(text.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture), text[(split + HeaderEnd.Length)..]);
    }

    private static bool IsComplete(string response)
    {
        var split = response.IndexOf(HeaderEnd, StringComparison.Ordinal);
        if (split < 0)
        {
            return false;
        }

        foreach (var line in response[..split].Split("\r\n"))
        {
            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
            {
                return Encoding.UTF8.GetByteCount(response[(split + HeaderEnd.Length)..]) >= int.Parse(line["Content-Length:".Length..].Trim(), System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        return false;
    }
}
