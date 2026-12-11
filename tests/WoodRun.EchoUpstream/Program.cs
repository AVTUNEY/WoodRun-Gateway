using System.Globalization;
using WoodRun.EchoUpstream;

var port = args.Length > 0 ? int.Parse(args[0], CultureInfo.InvariantCulture) : 8080;
await using var server = new EchoServer(port);
server.Start();
Console.WriteLine($"echo upstream listening on {server.Port}");

var shutdown = new TaskCompletionSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.TrySetResult();
};
AppDomain.CurrentDomain.ProcessExit += (_, _) => shutdown.TrySetResult();
await shutdown.Task;
