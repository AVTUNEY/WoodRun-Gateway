namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class GrpcTargetServices
{
    public static byte[]? Reply(string path, GrpcWireFields request) => path switch
    {
        "/targetservice.Bouncer/SayHello" => new GrpcWireWriter().Text(1, "hello " + request.Text(1)).Flag(2, request.Flag(2)).ToArray(),
        "/targetservice.Bouncer/BounceIt" => BounceIt(request),
        "/targetservice.Bouncer/GrowTail" => GrowTail(request),
        "/targetservice.Bouncer/Echo" => Echo(request),
        "/hello.HelloService/SayHello" => new GrpcWireWriter().Text(1, "hello " + request.Text(1)).ToArray(),
        _ => null,
    };

    public static string UnknownMethodMessage(string path)
    {
        var parts = path.Split('/');
        return $"unknown method {parts[^1]} for service {parts[^2]}";
    }

    private static byte[] BounceIt(GrpcWireFields request)
    {
        var when = Instant(request.Message(2));
        var now = Instant(request.Message(3));
        var ago = (long)Math.Floor((now - when).TotalSeconds);
        var timeMessage = $"{when:yyyy-MM-dd'T'HH:mm:ss'Z'} was {GrpcGoDuration.Format(ago)} ago";
        return new GrpcWireWriter()
            .Text(1, "hello " + request.Text(1))
            .Text(2, timeMessage)
            .Message(3, Timestamp(now))
            .ToArray();
    }

    private static byte[] GrowTail(GrpcWireFields request)
    {
        var tail = request.Message(4);
        return new GrpcWireWriter()
            .Text(1, request.Text(1))
            .Message(2, Limb(request.Message(2), 0))
            .Message(3, Limb(request.Message(3), 0))
            .Message(4, Limb(tail, 1))
            .ToArray();
    }

    private static byte[] Echo(GrpcWireFields request)
    {
        var reply = new GrpcWireWriter();
        foreach (var item in request.Texts(1))
        {
            reply.Text(1, item);
        }

        return reply.Text(2, request.Text(2)).ToArray();
    }

    private static GrpcWireWriter? Limb(GrpcWireFields? limb, int growth) =>
        limb is null ? null : new GrpcWireWriter().Integer(1, limb.Integer(1) + growth).Text(2, limb.Text(2));

    private static DateTime Instant(GrpcWireFields? timestamp) =>
        DateTime.UnixEpoch.AddSeconds(timestamp?.Integer(1) ?? 0).AddTicks((timestamp?.Integer(2) ?? 0) / 100);

    private static GrpcWireWriter Timestamp(DateTime instant)
    {
        var elapsed = instant - DateTime.UnixEpoch;
        var seconds = elapsed.Ticks / TimeSpan.TicksPerSecond;
        return new GrpcWireWriter().Integer(1, seconds).Integer(2, elapsed.Ticks % TimeSpan.TicksPerSecond * 100);
    }
}
