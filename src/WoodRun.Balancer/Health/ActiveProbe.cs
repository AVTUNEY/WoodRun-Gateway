using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using WoodRun.Core.Entities;

namespace WoodRun.Balancer.Health;

internal static partial class ActiveProbe
{
    private const int StatusLineLimit = 4096;

    public static async Task RunAsync(BalancerAddress address, ActiveHealthcheck check, string? hostHeader, HealthRules rules, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(check.Timeout ?? 1));
        using var socket = new Socket(address.Ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(address.Ip, address.Port, deadline.Token);
            if (check.Type == HealthcheckType.Tcp)
            {
                PassiveReports.Success(address.Health, rules);
                return;
            }

            await using var stream = await OpenStreamAsync(socket, address, check, hostHeader, deadline.Token);
            var status = await ExchangeAsync(stream, address, check, hostHeader, deadline.Token);
            PassiveReports.HttpStatus(address.Health, rules, status);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            PassiveReports.Timeout(address.Health, rules);
        }
        catch (Exception exception) when (exception is SocketException or IOException or System.Security.Authentication.AuthenticationException)
        {
            PassiveReports.TcpFailure(address.Health, rules);
        }
    }

    private static async Task<Stream> OpenStreamAsync(Socket socket, BalancerAddress address, ActiveHealthcheck check, string? hostHeader, CancellationToken cancellationToken)
    {
        var network = new NetworkStream(socket, ownsSocket: false);
        if (check.Type != HealthcheckType.Https)
        {
            return network;
        }

        var tls = new SslStream(network, leaveInnerStreamOpen: false);
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
        {
            TargetHost = check.HttpsSni ?? hostHeader ?? address.Target.Name,
            RemoteCertificateValidationCallback = check.HttpsVerifyCertificate ? null : AcceptPresentedCertificate,
        }, cancellationToken);
        return tls;
    }

    private static async Task<int> ExchangeAsync(Stream stream, BalancerAddress address, ActiveHealthcheck check, string? hostHeader, CancellationToken cancellationToken)
    {
        var headers = new StringBuilder();
        foreach (var (name, values) in check.Headers ?? new Dictionary<string, IReadOnlyList<string>>())
        {
            foreach (var value in values)
            {
                headers.Append(name).Append(": ").Append(value).Append("\r\n");
            }
        }

        var host = hostHeader ?? address.Target.Name;
        var request = $"GET {check.HttpPath ?? "/"} HTTP/1.0\r\n{headers}Host: {host}\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(request), cancellationToken);
        var line = await ReadLineAsync(stream, cancellationToken);
        var match = StatusLine().Match(line);
        return match.Success ? int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
    }

    private static async Task<string> ReadLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[1];
        var line = new StringBuilder();
        while (line.Length < StatusLineLimit && await stream.ReadAsync(buffer, cancellationToken) == 1 && buffer[0] != '\n')
        {
            line.Append((char)buffer[0]);
        }

        return line.ToString().TrimEnd('\r');
    }

    private static bool AcceptPresentedCertificate(object sender, System.Security.Cryptography.X509Certificates.X509Certificate? certificate, System.Security.Cryptography.X509Certificates.X509Chain? chain, SslPolicyErrors errors) =>
        certificate is not null;

    [GeneratedRegex(@"^HTTP/\d+\.\d+\s+(\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StatusLine();
}
